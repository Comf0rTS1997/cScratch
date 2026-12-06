using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Settings;

public sealed class ImageReadPixelCompositorTests
{
    private static readonly Lazy<Func<BarcodeImage, BarcodeImage>> overWhite = new(SettingsAppAssembly.LoadOverWhite);

    [SettingsAppFact]
    public void OverWhite_OpaqueImage_ReturnsTheSameInstance()
    {
        BarcodeImage image = new(2, 1, [10, 20, 30, 255, 40, 50, 60, 255]);

        Assert.Same(image, overWhite.Value(image));
    }

    [SettingsAppTheory]
    [InlineData(0, 0, 0, 0, 255, 255, 255)]
    [InlineData(0, 0, 0, 128, 127, 127, 127)]
    [InlineData(0, 0, 128, 128, 127, 127, 255)]
    [InlineData(10, 20, 30, 64, 201, 211, 221)]
    public void OverWhite_PremultipliedPixel_FillsTheUncoveredShareWithWhite(byte blue, byte green, byte red, byte alpha, byte expectedBlue, byte expectedGreen, byte expectedRed)
    {
        BarcodeImage result = overWhite.Value(new BarcodeImage(1, 1, [blue, green, red, alpha]));

        Assert.Equal(new byte[] { expectedBlue, expectedGreen, expectedRed, 255 }, result.Bgra32Pixels);
    }

    [SettingsAppFact]
    public void OverWhite_MixedImage_KeepsOpaquePixelsAndLeavesTheInputAlone()
    {
        byte[] input = [1, 2, 3, 255, 0, 0, 0, 0];
        BarcodeImage image = new(2, 1, input);

        BarcodeImage result = overWhite.Value(image);

        Assert.Equal(new byte[] { 1, 2, 3, 255, 255, 255, 255, 255 }, result.Bgra32Pixels);
        Assert.Equal(new byte[] { 1, 2, 3, 255, 0, 0, 0, 0 }, input);
        Assert.Equal(2, result.Width);
        Assert.Equal(1, result.Height);
    }

    [SettingsAppFact]
    public void OverWhite_NullImage_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => overWhite.Value(null!));
    }
}
