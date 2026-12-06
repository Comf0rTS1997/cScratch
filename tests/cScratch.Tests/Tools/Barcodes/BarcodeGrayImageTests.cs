using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

public sealed class BarcodeGrayImageTests
{
    [Theory]
    [InlineData(0, 0, 0, 255, 0)]
    [InlineData(255, 255, 255, 255, 255)]
    [InlineData(0, 0, 0, 0, 255)]
    [InlineData(0, 0, 0, 128, 127)]
    [InlineData(128, 128, 128, 128, 255)]
    public void FromBgra_PremultipliedPixel_IsCompositedOverWhite(byte blue, byte green, byte red, byte alpha, byte expected)
    {
        var image = new BarcodeImage(1, 1, [blue, green, red, alpha]);

        BarcodeGrayImage gray = BarcodeGrayImage.FromBgra(image);

        Assert.Equal(expected, gray.Luminance[0]);
    }

    [Fact]
    public void FromBgra_PremultipliedColour_AddsTheMissingCoverageAsWhite()
    {
        // Half-covering pure red is stored as red 128; straight blending would wrongly give 146.
        var image = new BarcodeImage(1, 1, [0, 0, 128, 128]);

        BarcodeGrayImage gray = BarcodeGrayImage.FromBgra(image);

        Assert.Equal(165, gray.Luminance[0]);
    }

    [Fact]
    public void FromBgra_FullyTransparentPixels_AreWhite()
    {
        var image = new BarcodeImage(4, 4, new byte[4 * 4 * BarcodeTestImages.BytesPerPixel]);

        BarcodeGrayImage gray = BarcodeGrayImage.FromBgra(image);

        Assert.All(gray.Luminance, level => Assert.Equal(byte.MaxValue, level));
    }

    [Fact]
    public void RotateCounterClockwise_FourTimes_RestoresTheImage()
    {
        byte[] levels = [1, 2, 3, 4, 5, 6];
        var image = new BarcodeGrayImage(3, 2, levels);

        BarcodeGrayImage rotated = image.RotateCounterClockwise();

        Assert.Equal(2, rotated.Width);
        Assert.Equal(3, rotated.Height);
        Assert.Equal([3, 6, 2, 5, 1, 4], rotated.Luminance);
        Assert.Equal(levels, rotated.RotateCounterClockwise().RotateCounterClockwise().RotateCounterClockwise().Luminance);
    }

    [Fact]
    public void Downscale_AveragesWholeBlocks()
    {
        var image = new BarcodeGrayImage(4, 2, [0, 100, 50, 50, 100, 200, 50, 150]);

        BarcodeGrayImage scaled = image.Downscale(2);

        Assert.Equal(2, scaled.Width);
        Assert.Equal(1, scaled.Height);
        Assert.Equal([100, 75], scaled.Luminance);
    }

    [Fact]
    public void RowAndColumn_ExtractASingleLine()
    {
        var image = new BarcodeGrayImage(3, 2, [1, 2, 3, 4, 5, 6]);

        Assert.Equal([5, 6], image.Row(1, 1, 2).Luminance);
        Assert.Equal([2, 5], image.Column(1, 0, 2).Luminance);
        Assert.Equal(1, image.Column(1, 0, 2).Height);
    }

    [Fact]
    public void PadSides_AddsLightPixelsOnBothEnds()
    {
        var image = new BarcodeGrayImage(2, 1, [0, 10]);

        BarcodeGrayImage padded = image.PadSides(2);

        Assert.Equal(6, padded.Width);
        Assert.Equal([255, 255, 0, 10, 255, 255], padded.Luminance);
    }

    [Fact]
    public void Invert_SwapsDarkAndLight()
    {
        var image = new BarcodeGrayImage(2, 1, [0, 200]);

        Assert.Equal([255, 55], image.Invert().Luminance);
    }
}
