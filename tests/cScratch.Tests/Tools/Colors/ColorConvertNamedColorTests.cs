using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

public sealed class ColorConvertNamedColorTests
{
    private const int CssNamedColorCount = 148;

    [Fact]
    public void Count_IsTheNumberOfCssNamedColors()
    {
        Assert.Equal(CssNamedColorCount, ColorConvertNamedColors.Count);
    }

    [Theory]
    [InlineData("red", 0xFF0000)]
    [InlineData("rebeccapurple", 0x663399)]
    [InlineData("aliceblue", 0xF0F8FF)]
    [InlineData("yellowgreen", 0x9ACD32)]
    [InlineData("grey", 0x808080)]
    public void TryGetRgb_KnownName_ReturnsItsValue(string name, int rgb)
    {
        Assert.True(ColorConvertNamedColors.TryGetRgb(name, out int actual));
        Assert.Equal(rgb, actual);
    }

    [Theory]
    [InlineData("")]
    [InlineData("reddish")]
    [InlineData("RED")]
    [InlineData("transparent")]
    public void TryGetRgb_UnknownOrUpperCaseName_IsNotFound(string name)
    {
        Assert.False(ColorConvertNamedColors.TryGetRgb(name, out _));
    }

    [Theory]
    [InlineData(255, 0, 0, "red")]
    [InlineData(102, 51, 153, "rebeccapurple")]
    [InlineData(0, 255, 255, "cyan")]
    [InlineData(255, 0, 255, "magenta")]
    [InlineData(128, 128, 128, "gray")]
    [InlineData(105, 105, 105, "dimgray")]
    [InlineData(0, 0, 0, "black")]
    [InlineData(255, 255, 255, "white")]
    public void TryGetName_ExactColor_ReturnsTheUsualSpelling(int red, int green, int blue, string expected)
    {
        Assert.True(ColorConvertNamedColors.TryGetName((byte)red, (byte)green, (byte)blue, out string? name));
        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData(255, 0, 1)]
    [InlineData(1, 2, 3)]
    [InlineData(254, 254, 254)]
    public void TryGetName_NearMiss_IsNotFound(int red, int green, int blue)
    {
        Assert.False(ColorConvertNamedColors.TryGetName((byte)red, (byte)green, (byte)blue, out _));
    }

    [Fact]
    public void Names_ListsEveryNameOnce()
    {
        Assert.Equal(CssNamedColorCount, ColorConvertNamedColors.Names.Distinct().Count());
        Assert.All(ColorConvertNamedColors.Names, name => Assert.Equal(name.ToLowerInvariant(), name));
    }

    [Fact]
    public void EveryName_IsReadByTheParserAndFoundAgainAsTheSameColor()
    {
        foreach (string name in ColorConvertNamedColors.Names)
        {
            ColorConvertSwatch swatch = ColorConvertTestHelper.Swatch(name);

            Assert.True(ColorConvertNamedColors.TryGetName(swatch.Red, swatch.Green, swatch.Blue, out string? found), name);
            Assert.True(ColorConvertNamedColors.TryGetRgb(found, out int rgb));
            Assert.Equal((swatch.Red << 16) | (swatch.Green << 8) | swatch.Blue, rgb);
            Assert.Equal(255, swatch.Alpha);
        }
    }
}
