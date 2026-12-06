using cScratch.Core.Tools.Colors;

namespace cScratch.Tests.Tools.Colors;

public sealed class ColorPickBitmapTests
{
    [Fact]
    public void GetPixel_ReadsStraightBgraAsRgba()
    {
        // Two pixels: blue 0x11, green 0x22, red 0x33, alpha 0x44, then a fully opaque white one.
        byte[] pixels = [0x11, 0x22, 0x33, 0x44, 0xFF, 0xFF, 0xFF, 0xFF];
        ColorPickBitmap bitmap = new(2, 1, pixels);

        Assert.Equal(new ColorConvertSwatch(0x33, 0x22, 0x11, 0x44), bitmap.GetPixel(0, 0));
        Assert.Equal(new ColorConvertSwatch(255, 255, 255, 255), bitmap.GetPixel(1, 0));
    }

    [Fact]
    public void GetPixel_UsesRowMajorOrder()
    {
        byte[] pixels = new byte[2 * 2 * 4];
        pixels[(((1 * 2) + 0) * 4) + 2] = 200;
        ColorPickBitmap bitmap = new(2, 2, pixels);

        Assert.Equal(200, bitmap.GetPixel(0, 1).Red);
        Assert.Equal(0, bitmap.GetPixel(1, 0).Red);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(2, 0)]
    [InlineData(0, 2)]
    public void GetPixel_OutsideTheImage_Throws(int x, int y)
    {
        ColorPickBitmap bitmap = new(2, 2, new byte[16]);

        Assert.Throws<ArgumentOutOfRangeException>(() => bitmap.GetPixel(x, y));
    }

    [Fact]
    public void Constructor_WrongLength_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ColorPickBitmap(2, 2, new byte[15]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ColorPickBitmap(0, 2, []));
        Assert.Throws<ArgumentNullException>(() => new ColorPickBitmap(1, 1, null!));
    }

    [Fact]
    public void Describe_ShowsTheCoordinatesAndHex()
    {
        string text = ColorPickReadout.Describe(new ColorPickPixel(12, 34), new ColorConvertSwatch(0xFF, 0x88, 0x00, 0xFF));

        Assert.Equal("X 12, Y 34  #FF8800", text);
    }

    [Theory]
    [InlineData(255, 0, 0, 255, "#FF0000")]
    [InlineData(1, 2, 3, 128, "#01020380")]
    [InlineData(0, 0, 0, 0, "#00000000")]
    public void ToHex_AddsTheAlphaOnlyWhenNotOpaque(byte red, byte green, byte blue, byte alpha, string expected)
    {
        Assert.Equal(expected, ColorPickReadout.ToHex(new ColorConvertSwatch(red, green, blue, alpha)));
    }
}
