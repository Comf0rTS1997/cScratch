using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Settings;

public sealed class ImageReadPixelScalerTests
{
    private const int BytesPerPixel = 4;

    private static readonly Lazy<Func<BarcodeImage, int, BarcodeImage>> fitWithin = new(SettingsAppAssembly.LoadFitWithin);
    private static readonly Lazy<Func<int, int, long, (int Width, int Height)>> fitPixelCount = new(SettingsAppAssembly.LoadFitPixelCount);

    [SettingsAppFact]
    public void FitWithin_ImageThatFits_ReturnsTheSameInstance()
    {
        BarcodeImage image = Solid(40, 30, 10, 20, 30, 255);

        Assert.Same(image, fitWithin.Value(image, 40));
    }

    [SettingsAppTheory]
    [InlineData(200, 100, 100, 100, 50)]
    [InlineData(100, 200, 100, 50, 100)]
    [InlineData(300, 300, 100, 100, 100)]
    [InlineData(1000, 3, 100, 100, 1)]
    public void FitWithin_LargerImage_ScalesLongestSideToLimitKeepingAspectRatio(int width, int height, int limit, int expectedWidth, int expectedHeight)
    {
        BarcodeImage scaled = fitWithin.Value(Solid(width, height, 0, 0, 0, 255), limit);

        Assert.Equal(expectedWidth, scaled.Width);
        Assert.Equal(expectedHeight, scaled.Height);
        Assert.Equal(expectedWidth * expectedHeight * BytesPerPixel, scaled.Bgra32Pixels.Length);
    }

    [SettingsAppFact]
    public void FitWithin_SolidColour_KeepsEveryChannel()
    {
        BarcodeImage scaled = fitWithin.Value(Solid(64, 64, 10, 20, 30, 200), 16);

        for (int pixel = 0; pixel < scaled.Width * scaled.Height; pixel++)
        {
            Assert.Equal(new byte[] { 10, 20, 30, 200 }, scaled.Bgra32Pixels.AsSpan(pixel * BytesPerPixel, BytesPerPixel).ToArray());
        }
    }

    [SettingsAppFact]
    public void FitWithin_HalfBlackHalfWhite_AveragesEachBlock()
    {
        // A 4x1 strip of black, black, white, white shrunk to 2x1 gives one black and one white pixel.
        byte[] pixels = new byte[4 * BytesPerPixel];
        for (int pixel = 2; pixel < 4; pixel++)
        {
            Array.Fill(pixels, (byte)255, pixel * BytesPerPixel, BytesPerPixel);
        }

        BarcodeImage scaled = fitWithin.Value(new BarcodeImage(4, 1, pixels), 2);

        Assert.Equal(2, scaled.Width);
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, scaled.Bgra32Pixels.AsSpan(0, BytesPerPixel).ToArray());
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, scaled.Bgra32Pixels.AsSpan(BytesPerPixel, BytesPerPixel).ToArray());
    }

    [SettingsAppFact]
    public void FitWithin_ZeroLimit_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => fitWithin.Value(Solid(4, 4, 0, 0, 0, 255), 0));
    }

    [SettingsAppTheory]
    [InlineData(100, 100, 10_000)]
    [InlineData(100, 100, 20_000)]
    [InlineData(8000, 6000, 48_000_000)]
    public void FitPixelCount_SizeWithinLimit_IsUnchanged(int width, int height, long maxPixels)
    {
        Assert.Equal((width, height), fitPixelCount.Value(width, height, maxPixels));
    }

    [SettingsAppTheory]
    [InlineData(8000, 6000, 4_000_000)]
    [InlineData(20_000, 20_000, 40_000_000)]
    [InlineData(6000, 8000, 1_000_000)]
    [InlineData(30_000, 100, 1_000_000)]
    public void FitPixelCount_LargerSize_FitsTheLimitAndKeepsTheAspectRatio(int width, int height, long maxPixels)
    {
        (int scaledWidth, int scaledHeight) = fitPixelCount.Value(width, height, maxPixels);

        Assert.InRange((long)scaledWidth * scaledHeight, 1, maxPixels);

        // Whole pixels cannot match the ratio exactly, so allow one pixel of drift on the short side.
        double expectedHeight = (double)scaledWidth * height / width;
        Assert.InRange(scaledHeight, expectedHeight - 1, expectedHeight + 1);
    }

    [SettingsAppTheory]
    [InlineData(1, 100_000_000, 1_000, 1, 1_000)]
    [InlineData(100_000_000, 1, 1_000, 1_000, 1)]
    public void FitPixelCount_ThinImage_KeepsTheLimitEvenWhenTheShortSideReachesOnePixel(int width, int height, long maxPixels, int expectedWidth, int expectedHeight)
    {
        Assert.Equal((expectedWidth, expectedHeight), fitPixelCount.Value(width, height, maxPixels));
    }

    [SettingsAppTheory]
    [InlineData(0, 10, 100)]
    [InlineData(10, 0, 100)]
    [InlineData(10, 10, 0)]
    public void FitPixelCount_NonPositiveArgument_Throws(int width, int height, long maxPixels)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => fitPixelCount.Value(width, height, maxPixels));
    }

    private static BarcodeImage Solid(int width, int height, byte blue, byte green, byte red, byte alpha)
    {
        byte[] pixels = new byte[width * height * BytesPerPixel];
        for (int offset = 0; offset < pixels.Length; offset += BytesPerPixel)
        {
            pixels[offset] = blue;
            pixels[offset + 1] = green;
            pixels[offset + 2] = red;
            pixels[offset + 3] = alpha;
        }

        return new BarcodeImage(width, height, pixels);
    }
}
