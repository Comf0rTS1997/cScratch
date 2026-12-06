using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

public sealed class ColorConvertConverterTests
{
    private const double RoundTripTolerance = 1e-9;
    private const double LchRoundTripTolerance = 1e-4;
    private const double OklchRoundTripTolerance = 1e-6;
    private const double ReferenceTolerance = 1e-3;
    private const double LabTolerance = 0.02;
    private const double XyzTolerance = 1e-4;

    private static readonly ColorConvertSpace[] AllSpaces = Enum.GetValues<ColorConvertSpace>();

    public static TheoryData<ColorConvertSpace> Spaces() => new(AllSpaces);

    public static TheoryData<double, double, double> SampleSrgbColors() => new()
    {
        { 0, 0, 0 },
        { 1, 1, 1 },
        { 0.5, 0.5, 0.5 },
        { 1, 0, 0 },
        { 0, 1, 0 },
        { 0, 0, 1 },
        { 0.2, 0.4, 0.6 },
        { 0.9, 0.1, 0.5 },
        { 0.05, 0.8, 0.3 },
        { 0.01, 0.02, 0.03 }
    };

    [Theory]
    [MemberData(nameof(Spaces))]
    public void Convert_SrgbToEverySpaceAndBack_ReturnsTheSameColor(ColorConvertSpace space)
    {
        double tolerance = space switch
        {
            ColorConvertSpace.Lch => LchRoundTripTolerance,
            ColorConvertSpace.Oklch => OklchRoundTripTolerance,
            _ => RoundTripTolerance
        };

        foreach (object[] sample in SampleSrgbColors())
        {
            ColorConvertColor original = ColorConvertColor.FromSrgb((double)sample[0], (double)sample[1], (double)sample[2], 0.5);

            ColorConvertColor there = ColorConvertConverter.Convert(original, space);
            ColorConvertColor back = ColorConvertConverter.Convert(there, ColorConvertSpace.Srgb);

            Assert.Equal(space, there.Space);
            Assert.Equal(0.5, there.Alpha);
            ColorConvertTestHelper.AssertTriple(back.Channels, original.Channels.First, original.Channels.Second, original.Channels.Third, tolerance);
        }
    }

    [Theory]
    [MemberData(nameof(Spaces))]
    public void Convert_ToTheSameSpace_ReturnsTheColorUntouched(ColorConvertSpace space)
    {
        ColorConvertColor color = new(space, new ColorConvertTriple(0.3, 0.2, 0.1), 0.25);

        Assert.Equal(color, ColorConvertConverter.Convert(color, space));
    }

    [Theory]
    [MemberData(nameof(Spaces))]
    public void Convert_BetweenAnyTwoSpaces_AgreesWithGoingThroughSrgb(ColorConvertSpace first)
    {
        ColorConvertColor start = ColorConvertColor.FromSrgb(0.2, 0.4, 0.6, 1);

        foreach (ColorConvertSpace second in AllSpaces)
        {
            ColorConvertColor direct = ColorConvertConverter.Convert(ColorConvertConverter.Convert(start, first), second);
            ColorConvertColor viaSrgb = ColorConvertConverter.Convert(start, second);

            ColorConvertTestHelper.AssertTriple(direct.Channels, viaSrgb.Channels.First, viaSrgb.Channels.Second, viaSrgb.Channels.Third, LchRoundTripTolerance * 10);
        }
    }

    [Fact]
    public void Convert_WideGamutColor_KeepsOutOfRangeChannelsInsteadOfClipping()
    {
        ColorConvertColor p3Red = new(ColorConvertSpace.DisplayP3, new ColorConvertTriple(1, 0, 0), 1);

        ColorConvertColor srgb = ColorConvertConverter.Convert(p3Red, ColorConvertSpace.Srgb);
        ColorConvertColor back = ColorConvertConverter.Convert(srgb, ColorConvertSpace.DisplayP3);

        Assert.True(srgb.Channels.First > 1);
        Assert.True(srgb.Channels.Second < 0);
        Assert.True(srgb.Channels.Third < 0);
        ColorConvertTestHelper.AssertTriple(back.Channels, 1, 0, 0, RoundTripTolerance);
    }

    [Fact]
    public void Convert_DisplayP3Red_MatchesTheCssColor4Value()
    {
        ColorConvertTriple srgb = ColorConvertTestHelper.InSpace("color(display-p3 1 0 0)", ColorConvertSpace.Srgb);

        ColorConvertTestHelper.AssertTriple(srgb, 1.09299, -0.22674, -0.15013, ReferenceTolerance);
    }

    [Fact]
    public void Convert_DisplayP3White_IsSrgbWhite()
    {
        ColorConvertTriple srgb = ColorConvertTestHelper.InSpace("color(display-p3 1 1 1)", ColorConvertSpace.Srgb);

        ColorConvertTestHelper.AssertTriple(srgb, 1, 1, 1, 1e-6);
    }

    [Theory]
    [InlineData("red", 54.2905, 80.8049, 69.8910)]
    [InlineData("lime", 87.8185, -79.2711, 80.9946)]
    [InlineData("blue", 29.5683, 68.29, -112.03)]
    [InlineData("white", 100, 0, 0)]
    [InlineData("black", 0, 0, 0)]
    public void Convert_NamedColor_MatchesTheReferenceLab(string name, double lightness, double a, double b)
    {
        ColorConvertTriple lab = ColorConvertTestHelper.InSpace(name, ColorConvertSpace.Lab);

        ColorConvertTestHelper.AssertTriple(lab, lightness, a, b, LabTolerance);
    }

    [Fact]
    public void Convert_Red_MatchesTheReferenceLch()
    {
        ColorConvertTriple lch = ColorConvertTestHelper.InSpace("red", ColorConvertSpace.Lch);

        ColorConvertTestHelper.AssertTriple(lch, 54.2905, 106.839, 40.8526, LabTolerance);
    }

    [Theory]
    [InlineData("red", 0.62796, 0.22486, 0.12585)]
    [InlineData("lime", 0.86644, -0.23389, 0.17950)]
    [InlineData("blue", 0.45201, -0.03246, -0.31153)]
    [InlineData("white", 1, 0, 0)]
    [InlineData("black", 0, 0, 0)]
    public void Convert_NamedColor_MatchesTheReferenceOklab(string name, double lightness, double a, double b)
    {
        ColorConvertTriple oklab = ColorConvertTestHelper.InSpace(name, ColorConvertSpace.Oklab);

        ColorConvertTestHelper.AssertTriple(oklab, lightness, a, b, XyzTolerance);
    }

    [Fact]
    public void Convert_Red_MatchesTheReferenceOklch()
    {
        ColorConvertTriple oklch = ColorConvertTestHelper.InSpace("red", ColorConvertSpace.Oklch);

        ColorConvertTestHelper.AssertTriple(oklch, 0.62796, 0.25768, 29.2339, ReferenceTolerance);
    }

    [Fact]
    public void Convert_Red_MatchesTheReferenceXyz()
    {
        ColorConvertTestHelper.AssertTriple(ColorConvertTestHelper.InSpace("red", ColorConvertSpace.XyzD65), 0.41239, 0.21264, 0.01933, XyzTolerance);
        ColorConvertTestHelper.AssertTriple(ColorConvertTestHelper.InSpace("red", ColorConvertSpace.XyzD50), 0.43607, 0.22249, 0.01392, XyzTolerance);
    }

    [Fact]
    public void Convert_White_LandsOnTheD65AndD50WhitePoints()
    {
        ColorConvertTestHelper.AssertTriple(ColorConvertTestHelper.InSpace("white", ColorConvertSpace.XyzD65), 0.95046, 1, 1.08906, XyzTolerance);
        ColorConvertTestHelper.AssertTriple(ColorConvertTestHelper.InSpace("white", ColorConvertSpace.XyzD50), 0.96430, 1, 0.82511, XyzTolerance);
    }

    [Fact]
    public void Convert_WideGamutWhites_AreTheSameWhite()
    {
        ColorConvertTriple white = ColorConvertTestHelper.InSpace("white", ColorConvertSpace.XyzD65);

        foreach (ColorConvertSpace space in new[] { ColorConvertSpace.DisplayP3, ColorConvertSpace.A98Rgb, ColorConvertSpace.Rec2020, ColorConvertSpace.ProphotoRgb })
        {
            ColorConvertColor wide = new(space, new ColorConvertTriple(1, 1, 1), 1);
            ColorConvertTriple xyz = ColorConvertConverter.Convert(wide, ColorConvertSpace.XyzD65).Channels;

            ColorConvertTestHelper.AssertTriple(xyz, white.First, white.Second, white.Third, 1e-6);
        }
    }

    [Fact]
    public void Convert_SrgbRed_MatchesTheReferenceRec2020AndA98()
    {
        ColorConvertTestHelper.AssertTriple(ColorConvertTestHelper.InSpace("red", ColorConvertSpace.Rec2020), 0.79198, 0.23098, 0.07376, ReferenceTolerance);
        ColorConvertTestHelper.AssertTriple(ColorConvertTestHelper.InSpace("red", ColorConvertSpace.A98Rgb), 0.85859, 0, 0, ReferenceTolerance);
    }

    [Fact]
    public void Convert_SrgbMidGray_IsLinearLightAtTheSrgbCurve()
    {
        ColorConvertTriple linear = ColorConvertTestHelper.InSpace("rgb(188 188 188)", ColorConvertSpace.SrgbLinear);

        ColorConvertTestHelper.AssertTriple(linear, 0.5029, 0.5029, 0.5029, ReferenceTolerance);
    }

    [Fact]
    public void Convert_AchromaticColor_HasPowerlessHuesWrittenAsZero()
    {
        ColorConvertColor gray = ColorConvertTestHelper.Parse("#808080");

        Assert.Equal(0, ColorConvertConverter.Convert(gray, ColorConvertSpace.Lch).Channels.Third);
        Assert.Equal(0, ColorConvertConverter.Convert(gray, ColorConvertSpace.Oklch).Channels.Third);
    }

    [Fact]
    public void Convert_NoneInOklch_CountsAsZero()
    {
        ColorConvertTriple srgb = ColorConvertTestHelper.InSpace("oklch(0.5 none none)", ColorConvertSpace.Srgb);

        Assert.Equal(srgb.First, srgb.Second, 1e-6);
        Assert.Equal(srgb.Second, srgb.Third, 1e-6);
    }

    [Theory]
    [InlineData(0, 0, 0, 0, 0, 0)]
    [InlineData(1, 0, 0, 0, 1, 0.5)]
    [InlineData(0, 1, 0, 120, 1, 0.5)]
    [InlineData(0, 0, 1, 240, 1, 0.5)]
    [InlineData(1, 1, 1, 0, 0, 1)]
    [InlineData(0.5, 0.5, 0.5, 0, 0, 0.5)]
    public void DeviceModels_RgbToHsl_MatchesTheDefinition(double red, double green, double blue, double hue, double saturation, double lightness)
    {
        ColorConvertTriple hsl = ColorConvertDeviceModels.RgbToHsl(new ColorConvertTriple(red, green, blue));

        ColorConvertTestHelper.AssertTriple(hsl, hue, saturation, lightness, RoundTripTolerance);
    }

    [Theory]
    [MemberData(nameof(SampleSrgbColors))]
    public void DeviceModels_RoundTrip_ReturnsTheSameRgb(double red, double green, double blue)
    {
        ColorConvertTriple rgb = new(red, green, blue);

        AssertRoundTrip(rgb, ColorConvertDeviceModels.RgbToHsl, ColorConvertDeviceModels.HslToRgb);
        AssertRoundTrip(rgb, ColorConvertDeviceModels.RgbToHwb, ColorConvertDeviceModels.HwbToRgb);
        AssertRoundTrip(rgb, ColorConvertDeviceModels.RgbToHsv, ColorConvertDeviceModels.HsvToRgb);
        ColorConvertTriple fromCmyk = ColorConvertDeviceModels.CmykToRgb(ColorConvertDeviceModels.RgbToCmyk(rgb));
        ColorConvertTestHelper.AssertTriple(fromCmyk, red, green, blue, RoundTripTolerance);
    }

    [Fact]
    public void DeviceModels_Hwb_OfRebeccaPurple_IsTwentyAndFortyPercent()
    {
        ColorConvertTriple hwb = ColorConvertDeviceModels.RgbToHwb(new ColorConvertTriple(0x66 / 255.0, 0x33 / 255.0, 0x99 / 255.0));

        ColorConvertTestHelper.AssertTriple(hwb, 270, 0.2, 0.4, RoundTripTolerance);
    }

    [Fact]
    public void DeviceModels_NearGray_HasNoHueOrSaturation()
    {
        ColorConvertTriple hsl = ColorConvertDeviceModels.RgbToHsl(new ColorConvertTriple(0.5, 0.5 + 1e-16, 0.5));

        Assert.Equal(0, hsl.First);
        Assert.Equal(0, hsl.Second);
    }

    [Fact]
    public void DeviceModels_Cmyk_OfBlack_UsesOnlyTheKeyChannel()
    {
        ColorConvertCmyk cmyk = ColorConvertDeviceModels.RgbToCmyk(new ColorConvertTriple(0, 0, 0));

        Assert.Equal(new ColorConvertCmyk(0, 0, 0, 1), cmyk);
    }

    private static void AssertRoundTrip(ColorConvertTriple rgb, Func<ColorConvertTriple, ColorConvertTriple> forward, Func<ColorConvertTriple, ColorConvertTriple> backward)
    {
        ColorConvertTriple back = backward(forward(rgb));

        ColorConvertTestHelper.AssertTriple(back, rgb.First, rgb.Second, rgb.Third, RoundTripTolerance);
    }
}
