namespace cScratch.Core.Tools.Barcodes;

/// <summary>An 8-bit luminance image, which is all the ZXing decoders look at.</summary>
internal sealed record BarcodeGrayImage(int Width, int Height, byte[] Luminance)
{
    private const int BytesPerPixel = 4;
    private const int RedWeight = 306;
    private const int GreenWeight = 601;
    private const int BlueWeight = 117;
    private const int WeightShift = 10;
    private const int Opaque = byte.MaxValue;

    /// <summary>Converts premultiplied BGRA pixels, letting transparent areas count as white as they do on paper.</summary>
    internal static BarcodeGrayImage FromBgra(BarcodeImage image)
    {
        byte[] bgra = image.Bgra32Pixels;
        byte[] luminance = new byte[image.Width * image.Height];
        for (int pixel = 0; pixel < luminance.Length; pixel++)
        {
            int offset = pixel * BytesPerPixel;
            int gray = ((RedWeight * bgra[offset + 2]) + (GreenWeight * bgra[offset + 1]) + (BlueWeight * bgra[offset])) >> WeightShift;
            int alpha = bgra[offset + 3];
            luminance[pixel] = (byte)Math.Min(Opaque, gray + (Opaque - alpha));
        }

        return new BarcodeGrayImage(image.Width, image.Height, luminance);
    }

    /// <summary>Averages whole blocks of pixels so the result is the size divided by the factor.</summary>
    internal BarcodeGrayImage Downscale(int factor)
    {
        int width = Math.Max(1, Width / factor);
        int height = Math.Max(1, Height / factor);
        byte[] scaled = new byte[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                scaled[(y * width) + x] = AverageBlock(x * factor, y * factor, factor);
            }
        }

        return new BarcodeGrayImage(width, height, scaled);
    }

    /// <summary>Turns the image a quarter turn counter-clockwise, as the decoders only follow horizontal bars.</summary>
    internal BarcodeGrayImage RotateCounterClockwise()
    {
        byte[] rotated = new byte[Luminance.Length];
        for (int y = 0; y < Height; y++)
        {
            int rowStart = y * Width;
            for (int x = 0; x < Width; x++)
            {
                rotated[((Width - 1 - x) * Height) + y] = Luminance[rowStart + x];
            }
        }

        return new BarcodeGrayImage(Height, Width, rotated);
    }

    /// <summary>Swaps dark and light, because ZXing's own inversion fails for linear codes.</summary>
    internal BarcodeGrayImage Invert()
    {
        byte[] inverted = new byte[Luminance.Length];
        for (int index = 0; index < inverted.Length; index++)
        {
            inverted[index] = (byte)(Opaque - Luminance[index]);
        }

        return new BarcodeGrayImage(Width, Height, inverted);
    }

    /// <summary>A stretch of one row as an image a single pixel tall.</summary>
    internal BarcodeGrayImage Row(int y, int left, int length)
    {
        return Crop(left, y, length, 1);
    }

    /// <summary>A stretch of one column laid out as an image a single pixel tall.</summary>
    internal BarcodeGrayImage Column(int x, int top, int length)
    {
        byte[] column = new byte[length];
        for (int offset = 0; offset < length; offset++)
        {
            column[offset] = Luminance[((top + offset) * Width) + x];
        }

        return new BarcodeGrayImage(length, 1, column);
    }

    /// <summary>Adds light pixels to the left and right, so a code cut from its surroundings keeps a quiet zone.</summary>
    internal BarcodeGrayImage PadSides(int extension)
    {
        int width = Width + (2 * extension);
        byte[] padded = new byte[width * Height];
        Array.Fill(padded, (byte)Opaque);
        for (int y = 0; y < Height; y++)
        {
            Array.Copy(Luminance, y * Width, padded, (y * width) + extension, Width);
        }

        return new BarcodeGrayImage(width, Height, padded);
    }

    internal BarcodeGrayImage Crop(int left, int top, int width, int height)
    {
        byte[] cropped = new byte[width * height];
        for (int y = 0; y < height; y++)
        {
            Array.Copy(Luminance, ((top + y) * Width) + left, cropped, y * width, width);
        }

        return new BarcodeGrayImage(width, height, cropped);
    }

    private byte AverageBlock(int left, int top, int size)
    {
        int right = Math.Min(Width, left + size);
        int bottom = Math.Min(Height, top + size);
        int sum = 0;
        for (int y = top; y < bottom; y++)
        {
            int rowStart = y * Width;
            for (int x = left; x < right; x++)
            {
                sum += Luminance[rowStart + x];
            }
        }

        return (byte)(sum / ((right - left) * (bottom - top)));
    }
}
