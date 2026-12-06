using cScratch.Core.Tools.Barcodes;

namespace cScratch.Images;

/// <summary>Shrinks BGRA pixels by averaging blocks, for engines that accept only images up to a size limit.</summary>
public static class ImageReadPixelScaler
{
    private const int BytesPerPixel = 4;
    private const int RoundingDivisor = 2;

    /// <summary>Returns the image itself when it fits, otherwise a copy scaled to fit with its aspect ratio kept.</summary>
    public static BarcodeImage FitWithin(BarcodeImage image, int maxDimension)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDimension, 1);
        int longest = Math.Max(image.Width, image.Height);
        if (longest <= maxDimension)
        {
            return image;
        }

        double scale = (double)maxDimension / longest;
        int width = Math.Max(1, (int)(image.Width * scale));
        int height = Math.Max(1, (int)(image.Height * scale));
        return Downscale(image, width, height);
    }

    /// <summary>Returns the size unchanged when it holds at most maxPixels, otherwise the largest size with the same aspect ratio that does.</summary>
    public static (int Width, int Height) FitPixelCount(int width, int height, long maxPixels)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPixels, 1);
        long pixels = (long)width * height;
        if (pixels <= maxPixels)
        {
            return (width, height);
        }

        double scale = Math.Sqrt((double)maxPixels / pixels);
        int scaledWidth = Math.Max(1, (int)(width * scale));
        int scaledHeight = Math.Max(1, (int)(height * scale));

        // Rounding the short side of a thin image up to one pixel can break the limit, so the long side gives way.
        if ((long)scaledWidth * scaledHeight > maxPixels)
        {
            return scaledWidth <= scaledHeight ? (scaledWidth, (int)(maxPixels / scaledWidth)) : ((int)(maxPixels / scaledHeight), scaledHeight);
        }

        return (scaledWidth, scaledHeight);
    }

    private static BarcodeImage Downscale(BarcodeImage source, int width, int height)
    {
        byte[] pixels = new byte[checked(width * height * BytesPerPixel)];
        for (int y = 0; y < height; y++)
        {
            int top = SourceEdge(y, source.Height, height);
            int bottom = Math.Max(top + 1, SourceEdge(y + 1, source.Height, height));
            for (int x = 0; x < width; x++)
            {
                int left = SourceEdge(x, source.Width, width);
                int right = Math.Max(left + 1, SourceEdge(x + 1, source.Width, width));
                Span<byte> target = pixels.AsSpan(((y * width) + x) * BytesPerPixel, BytesPerPixel);
                AverageBlock(source, left, right, top, bottom, target);
            }
        }

        return new BarcodeImage(width, height, pixels);
    }

    private static int SourceEdge(int destinationIndex, int sourceLength, int destinationLength)
    {
        return (int)((long)destinationIndex * sourceLength / destinationLength);
    }

    private static void AverageBlock(BarcodeImage source, int left, int right, int top, int bottom, Span<byte> target)
    {
        ReadOnlySpan<byte> input = source.Bgra32Pixels;
        Span<long> sums = stackalloc long[BytesPerPixel];
        for (int y = top; y < bottom; y++)
        {
            for (int x = left; x < right; x++)
            {
                int offset = ((y * source.Width) + x) * BytesPerPixel;
                for (int channel = 0; channel < BytesPerPixel; channel++)
                {
                    sums[channel] += input[offset + channel];
                }
            }
        }

        long count = (long)(right - left) * (bottom - top);
        for (int channel = 0; channel < BytesPerPixel; channel++)
        {
            target[channel] = (byte)((sums[channel] + (count / RoundingDivisor)) / count);
        }
    }
}
