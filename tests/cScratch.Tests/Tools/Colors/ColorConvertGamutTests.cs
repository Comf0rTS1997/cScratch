using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

public sealed class ColorConvertGamutTests
{
    private const double JustNoticeableDifference = 0.02;
    private const double HueTolerance = 5;
    private const double Epsilon = 1e-12;

    [Theory]
    [InlineData("color(display-p3 1 0 0)")]
    [InlineData("color(display-p3 0 1 0)")]
    [InlineData("color(display-p3 0 0 1)")]
    [InlineData("color(rec2020 0 1 0)")]
    [InlineData("color(prophoto-rgb 1 0.5 0)")]
    [InlineData("oklch(0.7 0.4 150)")]
    [InlineData("oklch(0.5 0.3 20)")]
    [InlineData("oklch(0.9 0.3 280)")]
    [InlineData("lab(50 120 -100)")]
    [InlineData("lch(70 150 300)")]
    [InlineData("color(srgb 1.2 0.5 -0.2)")]
    [InlineData("color(xyz-d65 0.2 0.8 0.1)")]
    public void ToSrgbGamut_OutOfGamutColor_LandsInsideSrgb(string text)
    {
        ColorConvertColor color = ColorConvertTestHelper.Parse(text);

        ColorConvertTriple mapped = ColorConvertGamut.ToSrgbGamut(color, out bool wasMapped);

        Assert.True(wasMapped);
        AssertInRange(mapped);
    }

    [Theory]
    [InlineData("color(display-p3 1 0 0)")]
    [InlineData("color(display-p3 0 1 0)")]
    [InlineData("color(display-p3 0 0 1)")]
    [InlineData("oklch(0.7 0.4 150)")]
    [InlineData("oklch(0.5 0.3 20)")]
    public void ToSrgbGamut_KeepsLightnessAndHueAndReducesChroma(string text)
    {
        ColorConvertColor color = ColorConvertTestHelper.Parse(text);
        ColorConvertTriple origin = ColorConvertConverter.Convert(color, ColorConvertSpace.Oklch).Channels;

        ColorConvertTriple mapped = ColorConvertGamut.ToSrgbGamut(color, out _);

        ColorConvertTriple result = ColorConvertConverter.Convert(ColorConvertColor.FromSrgb(mapped.First, mapped.Second, mapped.Third, 1), ColorConvertSpace.Oklch).Channels;
        Assert.Equal(origin.First, result.First, JustNoticeableDifference);
        Assert.True(result.Second < origin.Second);
        Assert.True(Math.Abs(HueDifference(origin.Third, result.Third)) < HueTolerance);
    }

    [Fact]
    public void ToSrgbGamut_DisplayP3Red_StaysAClearRed()
    {
        ColorConvertColor color = ColorConvertTestHelper.Parse("color(display-p3 1 0 0)");

        ColorConvertTriple mapped = ColorConvertGamut.ToSrgbGamut(color, out _);

        Assert.True(mapped.First > 0.95);
        Assert.True(mapped.Second < 0.35);
        Assert.True(mapped.Third < 0.35);
    }

    [Fact]
    public void ToSrgbGamut_MappedColor_IsWithinTheJustNoticeableDifferenceOfTheClippedOne()
    {
        ColorConvertColor color = ColorConvertTestHelper.Parse("color(display-p3 1 0 0)");
        ColorConvertTriple origin = ColorConvertConverter.Convert(color, ColorConvertSpace.Oklab).Channels;

        ColorConvertTriple mapped = ColorConvertGamut.ToSrgbGamut(color, out _);

        ColorConvertTriple result = ColorConvertConverter.Convert(ColorConvertColor.FromSrgb(mapped.First, mapped.Second, mapped.Third, 1), ColorConvertSpace.Oklab).Channels;
        double distance = Math.Sqrt(Math.Pow(origin.First - result.First, 2) + Math.Pow(origin.Second - result.Second, 2) + Math.Pow(origin.Third - result.Third, 2));
        Assert.True(distance < JustNoticeableDifference * 3, $"The mapped color is {distance} away from the original.");
    }

    [Theory]
    [InlineData("rgb(10 20 30)")]
    [InlineData("#ff0000")]
    [InlineData("hsl(210 50% 40%)")]
    [InlineData("color(display-p3 0.5 0.5 0.5)")]
    [InlineData("oklch(0.6 0.1 200)")]
    [InlineData("lab(50 20 -30)")]
    [InlineData("color(srgb 1.00005 0 0)")]
    public void ToSrgbGamut_InGamutColor_IsNotMapped(string text)
    {
        ColorConvertColor color = ColorConvertTestHelper.Parse(text);

        ColorConvertTriple result = ColorConvertGamut.ToSrgbGamut(color, out bool wasMapped);

        Assert.False(wasMapped);
        AssertInRange(result);
    }

    [Fact]
    public void ToSrgbGamut_InGamutColor_KeepsItsValue()
    {
        ColorConvertTriple result = ColorConvertGamut.ToSrgbGamut(ColorConvertTestHelper.Parse("rgb(10 20 30)"), out _);

        ColorConvertTestHelper.AssertTriple(result, 10 / 255.0, 20 / 255.0, 30 / 255.0, Epsilon);
    }

    [Fact]
    public void ToSrgbGamut_BarelyOutsideTheGamut_CountsAsOutside()
    {
        ColorConvertGamut.ToSrgbGamut(ColorConvertTestHelper.Parse("color(srgb 1.001 0 0)"), out bool wasMapped);

        Assert.True(wasMapped);
    }

    [Fact]
    public void ToSrgbGamut_MappedResult_IsAlreadyInGamut()
    {
        ColorConvertTriple mapped = ColorConvertGamut.ToSrgbGamut(ColorConvertTestHelper.Parse("color(display-p3 0 1 0)"), out _);

        ColorConvertGamut.ToSrgbGamut(ColorConvertColor.FromSrgb(mapped.First, mapped.Second, mapped.Third, 1), out bool mappedAgain);

        Assert.False(mappedAgain);
    }

    [Fact]
    public void ToSrgbGamut_LightnessAtOrAboveOne_IsWhite()
    {
        ColorConvertTriple mapped = ColorConvertGamut.ToSrgbGamut(ColorConvertTestHelper.Parse("oklch(1 0.3 40)"), out bool wasMapped);

        Assert.True(wasMapped);
        ColorConvertTestHelper.AssertTriple(mapped, 1, 1, 1, Epsilon);
    }

    [Fact]
    public void ToSrgbGamut_LightnessAtOrBelowZero_IsBlack()
    {
        ColorConvertTriple mapped = ColorConvertGamut.ToSrgbGamut(ColorConvertTestHelper.Parse("oklch(0 0.3 40)"), out bool wasMapped);

        Assert.True(wasMapped);
        ColorConvertTestHelper.AssertTriple(mapped, 0, 0, 0, Epsilon);
    }

    [Fact]
    public void ToSrgbGamut_GridOfOklchColors_AlwaysLandsInsideSrgb()
    {
        foreach (double lightness in new[] { 0.05, 0.2, 0.5, 0.8, 0.95 })
        {
            for (int hue = 0; hue < 360; hue += 15)
            {
                ColorConvertColor color = new(ColorConvertSpace.Oklch, new ColorConvertTriple(lightness, 0.4, hue), 1);

                ColorConvertTriple mapped = ColorConvertGamut.ToSrgbGamut(color, out _);

                AssertInRange(mapped);
            }
        }
    }

    [Fact]
    public void IsInSrgbGamut_UsesAToleranceForRoundingNoise()
    {
        Assert.True(ColorConvertGamut.IsInSrgbGamut(new ColorConvertTriple(1.00005, -0.00005, 0.5)));
        Assert.False(ColorConvertGamut.IsInSrgbGamut(new ColorConvertTriple(1.0002, 0, 0)));
        Assert.False(ColorConvertGamut.IsInSrgbGamut(new ColorConvertTriple(0, -0.0002, 0)));
    }

    private static void AssertInRange(ColorConvertTriple srgb)
    {
        Assert.InRange(srgb.First, 0, 1);
        Assert.InRange(srgb.Second, 0, 1);
        Assert.InRange(srgb.Third, 0, 1);
    }

    private static double HueDifference(double first, double second)
    {
        double difference = (second - first) % 360;
        return difference > 180 ? difference - 360 : difference < -180 ? difference + 360 : difference;
    }
}
