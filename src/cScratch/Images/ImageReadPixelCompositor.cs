using cScratch.Core.Tools.Barcodes;

namespace cScratch.Images;

/// <summary>Lays premultiplied BGRA pixels over white, for engines that ignore alpha and would read transparent areas as black.</summary>
public static class ImageReadPixelCompositor
{
    private const int BytesPerPixel = 4;
    private const int ColourChannelCount = 3;
    private const int AlphaOffset = 3;
    private const byte Opaque = 255;

    /// <summary>Returns the image itself when no pixel is transparent, otherwise an opaque copy.</summary>
    public static BarcodeImage OverWhite(BarcodeImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        ReadOnlySpan<byte> input = image.Bgra32Pixels;
        if (!HasTransparency(input))
        {
            return image;
        }

        byte[] output = new byte[input.Length];
        for (int offset = 0; offset < input.Length; offset += BytesPerPixel)
        {
            // A premultiplied colour already holds its share of the alpha, so white only fills the part the pixel leaves uncovered.
            int uncovered = Opaque - input[offset + AlphaOffset];
            for (int channel = 0; channel < ColourChannelCount; channel++)
            {
                output[offset + channel] = (byte)Math.Min(Opaque, input[offset + channel] + uncovered);
            }

            output[offset + AlphaOffset] = Opaque;
        }

        return new BarcodeImage(image.Width, image.Height, output);
    }

    private static bool HasTransparency(ReadOnlySpan<byte> pixels)
    {
        for (int offset = AlphaOffset; offset < pixels.Length; offset += BytesPerPixel)
        {
            if (pixels[offset] != Opaque)
            {
                return true;
            }
        }

        return false;
    }
}
