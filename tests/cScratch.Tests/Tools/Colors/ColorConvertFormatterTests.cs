using System.Globalization;
using System.Text.RegularExpressions;
using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

public sealed class ColorConvertFormatterTests
{
    private const int FormatCountWithoutName = 20;
    private static readonly Regex NumberPattern = new(@"-?\d+(\.\d+)?", RegexOptions.Compiled);

    private static readonly string[] ExpectedFormatNames =
    [
        "Hex",
        "ARGB hex",
        "RGB",
        "RGBA",
        "HSL",
        "HWB",
        "HSV",
        "CMYK",
        "Lab",
        "LCH",
        "OKLab",
        "OKLCH",
        "sRGB",
        "Linear sRGB",
        "Display P3",
        "A98 RGB",
        "ProPhoto RGB",
        "Rec. 2020",
        "XYZ D50",
        "XYZ D65"
    ];

    public static TheoryData<string> RoundTripColors() => new()
    {
        "#ff0000",
        "#336699",
        "#123456",
        "#fedcba",
        "#000000",
        "#ffffff",
        "#808080",
        "#010203",
        "#fe0000",
        "#4080c0",
        "#66339980",
        "rgb(12 200 99 / 0.3)",
        "rebeccapurple",
        "oklch(0.7 0.1 200)",
        "color(display-p3 0.2 0.5 0.9)"
    };

    [Fact]
    public void Format_Red_WritesEveryFormat()
    {
        IReadOnlyDictionary<string, string> values = FormatValues("red");

        Assert.Equal("#FF0000", values["Hex"]);
        Assert.Equal("#FFFF0000", values["ARGB hex"]);
        Assert.Equal("rgb(255 0 0)", values["RGB"]);
        Assert.Equal("rgba(255, 0, 0, 1)", values["RGBA"]);
        Assert.Equal("hsl(0 100% 50%)", values["HSL"]);
        Assert.Equal("hwb(0 0% 0%)", values["HWB"]);
        Assert.Equal("hsv(0, 100%, 100%)", values["HSV"]);
        Assert.Equal("cmyk(0%, 100%, 100%, 0%)", values["CMYK"]);
        Assert.Equal("lab(54.29 80.8 69.89)", values["Lab"]);
        Assert.Equal("lch(54.29 106.84 40.86)", values["LCH"]);
        Assert.Equal("oklab(0.628 0.2249 0.1258)", values["OKLab"]);
        Assert.Equal("oklch(0.628 0.2577 29.23)", values["OKLCH"]);
        Assert.Equal("color(srgb 1 0 0)", values["sRGB"]);
        Assert.Equal("color(srgb-linear 1 0 0)", values["Linear sRGB"]);
        Assert.Equal("color(display-p3 0.91749 0.20029 0.13856)", values["Display P3"]);
        Assert.Equal("color(rec2020 0.79198 0.23098 0.07376)", values["Rec. 2020"]);
        Assert.Equal("color(xyz-d65 0.41239 0.21264 0.01933)", values["XYZ D65"]);
        Assert.Equal("red", values["Name"]);
    }

    [Fact]
    public void Format_ListsTheFormatsInOrderAndNamesTheColorLast()
    {
        ColorConvertResult result = ColorConvertFormatter.Format(ColorConvertTestHelper.Parse("red"));

        Assert.Equal([.. ExpectedFormatNames, "Name"], result.Entries.Select(entry => entry.Name));
        Assert.All(result.Entries, entry => Assert.NotEmpty(entry.Details));
    }

    [Fact]
    public void Format_ColorWithNoName_OmitsTheNameRow()
    {
        ColorConvertResult result = ColorConvertFormatter.Format(ColorConvertTestHelper.Parse("#123456"));

        Assert.Equal(FormatCountWithoutName, result.Entries.Count);
        Assert.DoesNotContain(result.Entries, entry => entry.Name == "Name");
    }

    [Fact]
    public void Format_ArgbHex_IsTheOnlyFormatThatDoesNotReadBackAsTheSameColor()
    {
        ColorConvertResult result = ColorConvertFormatter.Format(ColorConvertTestHelper.Parse("#66339980"));

        IEnumerable<string> names = result.Entries.Where(entry => !entry.ReadsBackAsSameColor).Select(entry => entry.Name);

        Assert.Equal(new[] { "ARGB hex" }, names);
    }

    [Fact]
    public void Format_ArgbHex_ReadsBackAsAnotherColorWhenPastedAsIs()
    {
        ColorConvertResult result = ColorConvertFormatter.Format(ColorConvertTestHelper.Parse("#66339980"));
        string argb = result.Entries.Single(entry => entry.Name == "ARGB hex").Value;

        ColorConvertSwatch swatch = ColorConvertTestHelper.Swatch(argb);

        Assert.NotEqual(result.Swatch, swatch);
    }

    [Fact]
    public void Format_Alpha_IsAppendedWhereTheFormatHasAny()
    {
        IReadOnlyDictionary<string, string> values = FormatValues("rgb(255 0 0 / 0.5)");

        Assert.Equal("#FF000080", values["Hex"]);
        Assert.Equal("#80FF0000", values["ARGB hex"]);
        Assert.Equal("rgb(255 0 0 / 0.5)", values["RGB"]);
        Assert.Equal("rgba(255, 0, 0, 0.5)", values["RGBA"]);
        Assert.Equal("hsl(0 100% 50% / 0.5)", values["HSL"]);
        Assert.Equal("hwb(0 0% 0% / 0.5)", values["HWB"]);
        Assert.Equal("hsv(0, 100%, 100%, 0.5)", values["HSV"]);
        Assert.Equal("cmyk(0%, 100%, 100%, 0%, 0.5)", values["CMYK"]);
        Assert.Equal("color(srgb 1 0 0 / 0.5)", values["sRGB"]);
        Assert.StartsWith("lab(", values["Lab"]);
        Assert.EndsWith(" / 0.5)", values["Lab"]);
        Assert.EndsWith(" / 0.5)", values["OKLCH"]);
        Assert.False(values.ContainsKey("Name"));
    }

    [Fact]
    public void Format_Opaque_LeavesTheAlphaOutOfEveryFormatButTheFixedOnes()
    {
        IReadOnlyDictionary<string, string> values = FormatValues("rgb(1 2 3 / 100%)");

        Assert.Equal("#010203", values["Hex"]);
        Assert.Equal("#FF010203", values["ARGB hex"]);
        Assert.DoesNotContain("/", values["RGB"]);
        Assert.EndsWith(", 1)", values["RGBA"]);
    }

    [Fact]
    public void Format_Transparent_IsNamedTransparent()
    {
        Assert.Equal("transparent", FormatValues("transparent")["Name"]);
        Assert.Equal("transparent", FormatValues("rgb(0 0 0 / 0)")["Name"]);
        Assert.False(FormatValues("rgb(0 0 0 / 0.5)").ContainsKey("Name"));
        Assert.False(FormatValues("rgb(10 0 0 / 0)").ContainsKey("Name"));
    }

    [Fact]
    public void Format_Gray_HasNoHueAndTrimsTrailingZeros()
    {
        IReadOnlyDictionary<string, string> values = FormatValues("#808080");

        Assert.Equal("hsl(0 0% 50.2%)", values["HSL"]);
        Assert.Equal("hsv(0, 0%, 50.2%)", values["HSV"]);
        Assert.Equal("cmyk(0%, 0%, 0%, 49.8%)", values["CMYK"]);
        Assert.StartsWith("lch(53.5", values["LCH"]);
        Assert.EndsWith(" 0 0)", values["LCH"]);
        Assert.Equal("gray", values["Name"]);
    }

    [Fact]
    public void Format_RebeccaPurple_MatchesTheCssDefinition()
    {
        IReadOnlyDictionary<string, string> values = FormatValues("#663399");

        Assert.Equal("hsl(270 50% 40%)", values["HSL"]);
        Assert.Equal("hwb(270 20% 40%)", values["HWB"]);
        Assert.Equal("rebeccapurple", values["Name"]);
    }

    [Fact]
    public void Format_Black_NeverWritesANegativeZero()
    {
        IReadOnlyDictionary<string, string> values = FormatValues("black");

        Assert.Equal("oklab(0 0 0)", values["OKLab"]);
        Assert.Equal("lab(0 0 0)", values["Lab"]);
        Assert.Equal("color(xyz-d65 0 0 0)", values["XYZ D65"]);
        Assert.All(values.Values, value => Assert.DoesNotMatch(@"-0(?![\d.])", value));
    }

    [Fact]
    public void Format_CyanAndMagenta_UseTheUsualSpelling()
    {
        Assert.Equal("cyan", FormatValues("aqua")["Name"]);
        Assert.Equal("magenta", FormatValues("fuchsia")["Name"]);
        Assert.Equal("gray", FormatValues("grey")["Name"]);
    }

    [Fact]
    public void Format_Swatch_IsTheMappedEightBitColor()
    {
        ColorConvertResult result = ColorConvertFormatter.Format(ColorConvertTestHelper.Parse("rgb(10 20 30 / 0.5)"));

        Assert.Equal(new ColorConvertSwatch(10, 20, 30, 128), result.Swatch);
        Assert.False(result.WasGamutMapped);
    }

    [Fact]
    public void Format_OutOfGamutColor_MapsTheSrgbFormatsAndKeepsTheWideOnes()
    {
        ColorConvertResult result = ColorConvertFormatter.Format(ColorConvertTestHelper.Parse("color(display-p3 1 0 0)"));
        IReadOnlyDictionary<string, string> values = result.Entries.ToDictionary(entry => entry.Name, entry => entry.Value);

        Assert.True(result.WasGamutMapped);
        Assert.Equal("color(display-p3 1 0 0)", values["Display P3"]);
        Assert.Equal(HexFromSwatch(result.Swatch), values["Hex"]);
        Assert.All(NumberPattern.Matches(values["RGB"]).Select(match => double.Parse(match.Value, CultureInfo.InvariantCulture)), channel => Assert.InRange(channel, 0, 255));
        Assert.StartsWith("color(srgb 1.09", values["sRGB"]);
    }

    [Fact]
    public void Format_InGamutWideColor_IsNotReportedAsMapped()
    {
        ColorConvertResult result = ColorConvertFormatter.Format(ColorConvertTestHelper.Parse("color(display-p3 0.5 0.5 0.5)"));

        Assert.False(result.WasGamutMapped);
    }

    [Theory]
    [MemberData(nameof(RoundTripColors))]
    public void Format_EveryFormat_ReadsBackAsTheSameColor(string text)
    {
        ColorConvertResult result = ColorConvertFormatter.Format(ColorConvertTestHelper.Parse(text));

        foreach (ColorConvertEntry entry in result.Entries)
        {
            string readable = entry.ReadsBackAsSameColor ? entry.Value : "0x" + entry.Value[1..];

            ColorConvertSwatch swatch = ColorConvertTestHelper.Swatch(readable);

            ColorConvertTestHelper.AssertSwatch(swatch, result.Swatch.Red, result.Swatch.Green, result.Swatch.Blue, result.Swatch.Alpha, 1);
        }
    }

    [Fact]
    public void Format_InGamutWideColor_ReadsBackThroughItsOwnFormat()
    {
        ColorConvertColor original = ColorConvertTestHelper.Parse("color(display-p3 0.2 0.5 0.9)");
        ColorConvertResult result = ColorConvertFormatter.Format(original);
        string value = result.Entries.Single(entry => entry.Name == "Display P3").Value;

        ColorConvertColor back = ColorConvertTestHelper.Parse(value);

        ColorConvertTestHelper.AssertTriple(back.Channels, 0.2, 0.5, 0.9, 1e-5);
    }

    [Theory]
    [InlineData("lch(50 1000000 0)")]
    [InlineData("lab(50 1000000 -1000000)")]
    [InlineData("color(xyz 1000000 1000000 1000000)")]
    [InlineData("color(srgb -1000000 1000000 0)")]
    [InlineData("oklab(0.5 1000000 -1000000)")]
    [InlineData("oklch(0.5 1000000 90)")]
    [InlineData("color(prophoto-rgb 1000000 -1000000 1000000)")]
    [InlineData("color(rec2020 1000000 1000000 1000000)")]
    [InlineData("hsl(1000000deg 100% 50%)")]
    public void Format_ExtremeValues_StaysFinite(string text)
    {
        ColorConvertResult result = ColorConvertFormatter.Format(ColorConvertTestHelper.Parse(text));

        Assert.All(result.Entries, entry =>
        {
            Assert.DoesNotContain("NaN", entry.Value);
            Assert.DoesNotContain("Infinity", entry.Value);
            Assert.DoesNotContain("∞", entry.Value);
        });
    }

    [Fact]
    public void Format_NumbersUseTheInvariantCulture()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            IReadOnlyDictionary<string, string> values = FormatValues("rgb(255 0 0 / 0.5)");

            Assert.Equal("rgba(255, 0, 0, 0.5)", values["RGBA"]);
            Assert.Equal("lab(54.29 80.8 69.89 / 0.5)", values["Lab"]);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static Dictionary<string, string> FormatValues(string text)
    {
        return ColorConvertFormatter.Format(ColorConvertTestHelper.Parse(text)).Entries.ToDictionary(entry => entry.Name, entry => entry.Value);
    }

    private static string HexFromSwatch(ColorConvertSwatch swatch)
    {
        return $"#{swatch.Red:X2}{swatch.Green:X2}{swatch.Blue:X2}";
    }
}
