using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

public sealed class ColorConvertParserTests
{
    private const int Exact = 0;
    private const int OneLevel = 1;
    private const int Opaque = 255;
    private const int HalfAlpha = 128;
    private const double ChannelTolerance = 1e-12;

    [Theory]
    [InlineData("#f00", 255, 0, 0, Opaque)]
    [InlineData("#F00", 255, 0, 0, Opaque)]
    [InlineData("#f008", 255, 0, 0, 0x88)]
    [InlineData("#ff8000", 255, 128, 0, Opaque)]
    [InlineData("#FF800080", 255, 128, 0, 0x80)]
    [InlineData("ff8000", 255, 128, 0, Opaque)]
    [InlineData("f80", 255, 136, 0, Opaque)]
    [InlineData("f808", 255, 136, 0, 0x88)]
    [InlineData("ff800080", 255, 128, 0, 0x80)]
    [InlineData("  #ff8000  ", 255, 128, 0, Opaque)]
    public void Parse_Hex_ReadsEveryLength(string text, int red, int green, int blue, int alpha)
    {
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch(text), red, green, blue, alpha, Exact);
    }

    [Theory]
    [InlineData("0xFF8000", 255, 128, 0, Opaque)]
    [InlineData("0xff8000", 255, 128, 0, Opaque)]
    [InlineData("0x80FF8000", 255, 128, 0, 0x80)]
    [InlineData("0X00112233", 0x11, 0x22, 0x33, 0)]
    public void Parse_ZeroX_TreatsEightDigitsAsArgb(string text, int red, int green, int blue, int alpha)
    {
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch(text), red, green, blue, alpha, Exact);
    }

    [Theory]
    [InlineData("rgb(255, 128, 0)", 255, 128, 0, Opaque)]
    [InlineData("rgb(255 128 0)", 255, 128, 0, Opaque)]
    [InlineData("RGB(255 128 0)", 255, 128, 0, Opaque)]
    [InlineData("rgba(255, 128, 0, 0.5)", 255, 128, 0, HalfAlpha)]
    [InlineData("rgb(255, 128, 0, 0.5)", 255, 128, 0, HalfAlpha)]
    [InlineData("rgb(255 128 0 / 0.5)", 255, 128, 0, HalfAlpha)]
    [InlineData("rgb(255 128 0 / 50%)", 255, 128, 0, HalfAlpha)]
    [InlineData("rgb(255 128 0/.5)", 255, 128, 0, HalfAlpha)]
    [InlineData("rgb(100% 50% 0%)", 255, 128, 0, Opaque)]
    [InlineData("rgb(none 128 0)", 0, 128, 0, Opaque)]
    [InlineData("rgb(255 128 0 / none)", 255, 128, 0, 0)]
    [InlineData("rgb(300 -5 0)", 255, 0, 0, Opaque)]
    [InlineData("rgb(2.55e2 1.28e2 0)", 255, 128, 0, Opaque)]
    [InlineData("rgb(255 0 0 / 2)", 255, 0, 0, Opaque)]
    [InlineData("  rgb(  255  ,  128  ,  0  )  ", 255, 128, 0, Opaque)]
    public void Parse_Rgb_ReadsLegacyAndModernSyntax(string text, int red, int green, int blue, int alpha)
    {
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch(text), red, green, blue, alpha, Exact);
    }

    [Theory]
    [InlineData("hsl(120, 100%, 50%)", 0, 255, 0)]
    [InlineData("hsl(120 100% 50%)", 0, 255, 0)]
    [InlineData("hsl(120deg 100% 50%)", 0, 255, 0)]
    [InlineData("hsl(0.5turn 100% 50%)", 0, 255, 255)]
    [InlineData("hsl(200grad 100% 50%)", 0, 255, 255)]
    [InlineData("hsl(3.14159265358979rad 100% 50%)", 0, 255, 255)]
    [InlineData("hsl(480 100% 50%)", 0, 255, 0)]
    [InlineData("hsl(-240 100% 50%)", 0, 255, 0)]
    [InlineData("hsl(none 0% 50%)", 128, 128, 128)]
    [InlineData("hsl(120 100 50)", 0, 255, 0)]
    [InlineData("hsl(270 50% 40%)", 0x66, 0x33, 0x99)]
    [InlineData("hwb(0 0% 0%)", 255, 0, 0)]
    [InlineData("hwb(120 0% 0%)", 0, 255, 0)]
    [InlineData("hwb(270 20% 40%)", 0x66, 0x33, 0x99)]
    [InlineData("hwb(0 100% 100%)", 128, 128, 128)]
    public void Parse_HueFunctions_ReadAnglesInEveryUnit(string text, int red, int green, int blue)
    {
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch(text), red, green, blue, Opaque, Exact);
    }

    [Fact]
    public void Parse_Hsla_ReadsAlphaAsFourthValue()
    {
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch("hsla(120, 100%, 50%, 0.5)"), 0, 255, 0, HalfAlpha, Exact);
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch("hsl(120 100% 50% / 25%)"), 0, 255, 0, 64, Exact);
    }

    [Theory]
    [InlineData("lab(54.2905 80.8049 69.8910)", 255, 0, 0)]
    [InlineData("lab(54.2905% 80.8049 69.8910)", 255, 0, 0)]
    [InlineData("lch(54.2905 106.839 40.8526)", 255, 0, 0)]
    [InlineData("lch(54.2905 71.226% 0.113479turn)", 255, 0, 0)]
    [InlineData("oklab(0.62796 0.22486 0.12585)", 255, 0, 0)]
    [InlineData("oklab(62.796% 56.215% 31.4625%)", 255, 0, 0)]
    [InlineData("oklch(0.62796 0.25768 29.2339)", 255, 0, 0)]
    [InlineData("oklch(62.796% 64.42% 29.2339deg)", 255, 0, 0)]
    [InlineData("oklch(0.86644 0.29483 142.495)", 0, 255, 0)]
    [InlineData("oklab(0.45201 -0.03246 -0.31153)", 0, 0, 255)]
    [InlineData("lab(100 0 0)", 255, 255, 255)]
    [InlineData("oklab(0 0 0)", 0, 0, 0)]
    [InlineData("oklch(none none none)", 0, 0, 0)]
    public void Parse_PerceptualFunctions_ReadLabLchOklabAndOklch(string text, int red, int green, int blue)
    {
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch(text), red, green, blue, Opaque, OneLevel);
    }

    [Theory]
    [InlineData("srgb", ColorConvertSpace.Srgb)]
    [InlineData("srgb-linear", ColorConvertSpace.SrgbLinear)]
    [InlineData("display-p3", ColorConvertSpace.DisplayP3)]
    [InlineData("a98-rgb", ColorConvertSpace.A98Rgb)]
    [InlineData("prophoto-rgb", ColorConvertSpace.ProphotoRgb)]
    [InlineData("rec2020", ColorConvertSpace.Rec2020)]
    [InlineData("xyz", ColorConvertSpace.XyzD65)]
    [InlineData("xyz-d50", ColorConvertSpace.XyzD50)]
    [InlineData("xyz-d65", ColorConvertSpace.XyzD65)]
    public void Parse_ColorFunction_KeepsTheSpaceAndTheExactChannels(string id, ColorConvertSpace space)
    {
        ColorConvertColor color = ColorConvertTestHelper.Parse($"color({id} 0.25 50% none / 0.75)");

        Assert.Equal(space, color.Space);
        ColorConvertTestHelper.AssertTriple(color.Channels, 0.25, 0.5, 0, ChannelTolerance);
        Assert.Equal(0.75, color.Alpha, ChannelTolerance);
    }

    [Fact]
    public void Parse_ColorFunction_DoesNotClampOutOfGamutChannels()
    {
        ColorConvertColor color = ColorConvertTestHelper.Parse("color(display-p3 1.2 -0.3 0)");

        ColorConvertTestHelper.AssertTriple(color.Channels, 1.2, -0.3, 0, ChannelTolerance);
    }

    [Theory]
    [InlineData("red", 255, 0, 0, Opaque)]
    [InlineData("RED", 255, 0, 0, Opaque)]
    [InlineData("  RebeccaPurple ", 0x66, 0x33, 0x99, Opaque)]
    [InlineData("transparent", 0, 0, 0, 0)]
    [InlineData("lightgoldenrodyellow", 0xFA, 0xFA, 0xD2, Opaque)]
    public void Parse_Name_ReadsCssNames(string text, int red, int green, int blue, int alpha)
    {
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch(text), red, green, blue, alpha, Exact);
    }

    [Theory]
    [InlineData("255, 128, 0", 255, 128, 0, Opaque)]
    [InlineData("255 128 0", 255, 128, 0, Opaque)]
    [InlineData("255,128,0", 255, 128, 0, Opaque)]
    [InlineData("255 128 0 0.5", 255, 128, 0, HalfAlpha)]
    [InlineData("255, 128, 0, 0.5", 255, 128, 0, HalfAlpha)]
    [InlineData("300 -1 0", 255, 0, 0, Opaque)]
    [InlineData("  255   128   0  ", 255, 128, 0, Opaque)]
    public void Parse_ChannelList_ReadsSrgbBytes(string text, int red, int green, int blue, int alpha)
    {
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch(text), red, green, blue, alpha, Exact);
    }

    [Theory]
    [InlineData("hsv(120, 100%, 100%)", 0, 255, 0)]
    [InlineData("hsb(240 100% 50%)", 0, 0, 128)]
    [InlineData("hsv(0, 0%, 100%)", 255, 255, 255)]
    [InlineData("hsv(60deg 100% 100%)", 255, 255, 0)]
    [InlineData("cmyk(0%, 100%, 100%, 0%)", 255, 0, 0)]
    [InlineData("cmyk(0 100 100 0)", 255, 0, 0)]
    [InlineData("cmyk(0%, 0%, 0%, 100%)", 0, 0, 0)]
    [InlineData("cmyk(100%, 0%, 0%, 0%)", 0, 255, 255)]
    [InlineData("cmyk(0% 0% 0% 50%)", 128, 128, 128)]
    public void Parse_NonCssModels_ReadHsvAndCmyk(string text, int red, int green, int blue)
    {
        // Half values such as 127.5 may land on either side of the rounding point after the conversion.
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch(text), red, green, blue, Opaque, OneLevel);
    }

    [Fact]
    public void Parse_NonCssModels_ReadAlpha()
    {
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch("hsv(120, 100%, 100%, 0.5)"), 0, 255, 0, HalfAlpha, Exact);
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch("cmyk(0%, 100%, 100%, 0%, 0.5)"), 255, 0, 0, HalfAlpha, Exact);
        ColorConvertTestHelper.AssertSwatch(ColorConvertTestHelper.Swatch("cmyk(0% 100% 100% 0% / 0.5)"), 255, 0, 0, HalfAlpha, Exact);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#")]
    [InlineData("#12")]
    [InlineData("#12345")]
    [InlineData("#1234567")]
    [InlineData("#123456789")]
    [InlineData("#gg0000")]
    [InlineData("0x")]
    [InlineData("0x12345")]
    [InlineData("0xGG0000")]
    [InlineData("12")]
    [InlineData("12345")]
    [InlineData("notacolor")]
    [InlineData("reddish")]
    [InlineData("1 2")]
    [InlineData("1 2 3 4 5")]
    [InlineData("255 128 foo")]
    [InlineData("255 128 0%")]
    [InlineData("255 128 0deg")]
    [InlineData("255 128 0 / 0.5")]
    [InlineData("rgb(1 2)")]
    [InlineData("rgb(1, 2)")]
    [InlineData("rgb(1, 2, 3, 4, 5)")]
    [InlineData("rgb(1 2 3 4)")]
    [InlineData("rgb(1, 2 3)")]
    [InlineData("rgb(1 2, 3)")]
    [InlineData("rgb(1 2 3 / 4 / 5)")]
    [InlineData("rgb(1, 2, 3 / 4)")]
    [InlineData("rgb(1 2 3")]
    [InlineData("rgb(1 2 3))")]
    [InlineData("rgb(calc(1) 2 3)")]
    [InlineData("rgb()")]
    [InlineData("rgb(none, 1, 2)")]
    [InlineData("rgb(1deg 2 3)")]
    [InlineData("rgb(1 2 3 / 1deg)")]
    [InlineData("rgb(1,, 2, 3)")]
    [InlineData("rgb(1 2 3 /)")]
    [InlineData("rgb(1e999 0 0)")]
    [InlineData("rgb(NaN 0 0)")]
    [InlineData("rgb(Infinity 0 0)")]
    [InlineData("rgb(12abc 0 0)")]
    [InlineData("rgb(1.2.3 0 0)")]
    [InlineData("rgb(1e 0 0)")]
    [InlineData("rgb(-- 0 0)")]
    [InlineData("hsl(50% 1 1)")]
    [InlineData("hsl(1xyz 1 1)")]
    [InlineData("hsl(120 100% 50% 0.5)")]
    [InlineData("lab(1 2)")]
    [InlineData("oklch(0.5 0.1 20 30)")]
    [InlineData("foo(1 2 3)")]
    [InlineData("(255 0 0)")]
    [InlineData("color(foo 1 2 3)")]
    [InlineData("color(srgb 1 2)")]
    [InlineData("color(srgb)")]
    [InlineData("color(srgb, 1, 2, 3)")]
    [InlineData("color(1 2 3)")]
    [InlineData("cmyk(1 2 3)")]
    [InlineData("hsv(1 2)")]
    public void Parse_Malformed_IsRejectedWithAMessage(string text)
    {
        bool parsed = ColorConvertParser.TryParse(text, out _, out string error);

        Assert.False(parsed);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Parse_LongerThanTheLimit_IsRejected()
    {
        string text = "#" + new string('f', ColorConvertParser.MaxTextLength);

        bool parsed = ColorConvertParser.TryParse(text, out _, out string error);

        Assert.False(parsed);
        Assert.Contains(ColorConvertParser.MaxTextLength.ToString(), error);
    }

    [Fact]
    public void Parse_AtTheLimit_IsStillRead()
    {
        string text = "rgb(" + new string(' ', ColorConvertParser.MaxTextLength - "rgb(1 2 3)".Length) + "1 2 3)";

        Assert.Equal(ColorConvertParser.MaxTextLength, text.Length);
        Assert.True(ColorConvertParser.TryParse(text, out _, out _));
    }

    [Fact]
    public void Parse_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ColorConvertParser.TryParse(null!, out _, out _));
    }
}
