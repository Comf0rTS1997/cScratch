namespace cScratch.Core.Tools.Barcodes;

/// <summary>Finds the box around everything that differs from the background, so centre-seeking decoders get a tight view.</summary>
internal static class BarcodeContentCrop
{
    private const int LevelCount = byte.MaxValue + 1;
    private const int ContentContrast = 64;
    private const int PaddingDivisor = 8;
    private const int MinPadding = 8;

    /// <summary>The padded box around the content, or null when the image is a flat colour.</summary>
    internal static BarcodeReadPass? Find(BarcodeGrayImage image)
    {
        byte background = EstimateBackground(image);
        int left = image.Width;
        int top = image.Height;
        int right = -1;
        int bottom = -1;
        for (int y = 0; y < image.Height; y++)
        {
            int rowStart = y * image.Width;
            for (int x = 0; x < image.Width; x++)
            {
                if (Math.Abs(image.Luminance[rowStart + x] - background) <= ContentContrast)
                {
                    continue;
                }

                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = y;
            }
        }

        return right < 0 ? null : CreatePass(image, left, top, right, bottom);
    }

    private static BarcodeReadPass CreatePass(BarcodeGrayImage image, int left, int top, int right, int bottom)
    {
        int padding = Math.Max(MinPadding, Math.Max(right - left, bottom - top) / PaddingDivisor);
        int paddedLeft = Math.Max(0, left - padding);
        int paddedTop = Math.Max(0, top - padding);
        int paddedRight = Math.Min(image.Width, right + 1 + padding);
        int paddedBottom = Math.Min(image.Height, bottom + 1 + padding);
        BarcodeGrayImage cropped = image.Crop(paddedLeft, paddedTop, paddedRight - paddedLeft, paddedBottom - paddedTop);
        return new BarcodeReadPass(cropped, 1, paddedLeft, paddedTop);
    }

    private static byte EstimateBackground(BarcodeGrayImage image)
    {
        int[] histogram = new int[LevelCount];
        int count = 0;
        for (int x = 0; x < image.Width; x++)
        {
            histogram[image.Luminance[x]]++;
            histogram[image.Luminance[((image.Height - 1) * image.Width) + x]]++;
            count += 2;
        }

        for (int y = 0; y < image.Height; y++)
        {
            histogram[image.Luminance[y * image.Width]]++;
            histogram[image.Luminance[(y * image.Width) + image.Width - 1]]++;
            count += 2;
        }

        int seen = 0;
        int level = 0;
        while (seen * 2 < count)
        {
            seen += histogram[level++];
        }

        return (byte)Math.Max(0, level - 1);
    }
}
