using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

/// <summary>Test-only image helpers: a PNG reader for the encoder's output, plus rotate, paste and blank canvases.</summary>
internal static class BarcodeTestImages
{
    internal const int BytesPerPixel = 4;
    internal const int SignatureLength = 8;
    internal const int WidthOffset = 16;
    internal const int HeightOffset = 20;

    private const int ChunkHeaderLength = 8;
    private const int ChunkCrcLength = 4;
    private const int UInt32Length = 4;
    private const byte FilterNone = 0;
    private const byte White = byte.MaxValue;

    internal static readonly byte[] PngSignature = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];

    /// <summary>Decodes a PNG made by the barcode encoder (RGBA8, filter 0) into BGRA pixels.</summary>
    internal static BarcodeImage DecodePng(byte[] png)
    {
        Assert.Equal(PngSignature, png[..SignatureLength]);
        int width = 0;
        int height = 0;
        using var compressed = new MemoryStream();
        int offset = SignatureLength;
        while (offset < png.Length)
        {
            int length = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset, UInt32Length));
            string type = Encoding.ASCII.GetString(png, offset + UInt32Length, UInt32Length);
            ReadOnlySpan<byte> data = png.AsSpan(offset + ChunkHeaderLength, length);
            if (type == "IHDR")
            {
                width = (int)BinaryPrimitives.ReadUInt32BigEndian(data[..UInt32Length]);
                height = (int)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(UInt32Length, UInt32Length));
            }
            else if (type == "IDAT")
            {
                compressed.Write(data);
            }

            offset += ChunkHeaderLength + length + ChunkCrcLength;
        }

        compressed.Position = 0;
        using var inflater = new ZLibStream(compressed, CompressionMode.Decompress);
        using var raw = new MemoryStream();
        inflater.CopyTo(raw);
        return ToBgra(width, height, raw.ToArray());
    }

    /// <summary>The pixel at the position as a colour, converted from the image's BGRA order.</summary>
    internal static BarcodeColor GetPixel(BarcodeImage image, int x, int y)
    {
        int offset = ((y * image.Width) + x) * BytesPerPixel;
        byte[] pixels = image.Bgra32Pixels;
        return new BarcodeColor(pixels[offset + 2], pixels[offset + 1], pixels[offset], pixels[offset + 3]);
    }

    /// <summary>Converts straight-alpha BGRA, as a PNG holds it, to the premultiplied form the reader is given.</summary>
    internal static BarcodeImage Premultiply(BarcodeImage image)
    {
        byte[] pixels = (byte[])image.Bgra32Pixels.Clone();
        for (int offset = 0; offset < pixels.Length; offset += BytesPerPixel)
        {
            int alpha = pixels[offset + 3];
            for (int channel = 0; channel < BytesPerPixel - 1; channel++)
            {
                pixels[offset + channel] = (byte)(((pixels[offset + channel] * alpha) + (byte.MaxValue / 2)) / byte.MaxValue);
            }
        }

        return new BarcodeImage(image.Width, image.Height, pixels);
    }

    internal static BarcodeImage Blank(int width, int height)
    {
        byte[] pixels = new byte[width * height * BytesPerPixel];
        Array.Fill(pixels, White);
        return new BarcodeImage(width, height, pixels);
    }

    internal static BarcodeImage Noise(int width, int height, int seed)
    {
        byte[] pixels = new byte[width * height * BytesPerPixel];
        new Random(seed).NextBytes(pixels);
        for (int index = 3; index < pixels.Length; index += BytesPerPixel)
        {
            pixels[index] = White;
        }

        return new BarcodeImage(width, height, pixels);
    }

    /// <summary>Random black and white squares of the given side, like noise at the scale of barcode modules.</summary>
    internal static BarcodeImage BlockNoise(int width, int height, int block, int seed)
    {
        var random = new Random(seed);
        int blocksPerRow = (width + block - 1) / block;
        int blockRows = (height + block - 1) / block;
        bool[] dark = new bool[blocksPerRow * blockRows];
        for (int index = 0; index < dark.Length; index++)
        {
            dark[index] = random.Next(2) == 0;
        }

        byte[] pixels = new byte[width * height * BytesPerPixel];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                byte value = dark[((y / block) * blocksPerRow) + (x / block)] ? byte.MinValue : White;
                int offset = ((y * width) + x) * BytesPerPixel;
                pixels[offset] = value;
                pixels[offset + 1] = value;
                pixels[offset + 2] = value;
                pixels[offset + 3] = White;
            }
        }

        return new BarcodeImage(width, height, pixels);
    }

    /// <summary>Returns the image turned a quarter turn clockwise.</summary>
    internal static BarcodeImage RotateClockwise(BarcodeImage image)
    {
        byte[] rotated = new byte[image.Bgra32Pixels.Length];
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                int source = ((y * image.Width) + x) * BytesPerPixel;
                int target = ((x * image.Height) + (image.Height - 1 - y)) * BytesPerPixel;
                Array.Copy(image.Bgra32Pixels, source, rotated, target, BytesPerPixel);
            }
        }

        return new BarcodeImage(image.Height, image.Width, rotated);
    }

    internal static void FillBlack(BarcodeImage image, int left, int top, int width, int height)
    {
        for (int y = top; y < top + height; y++)
        {
            for (int x = left; x < left + width; x++)
            {
                int offset = ((y * image.Width) + x) * BytesPerPixel;
                Array.Clear(image.Bgra32Pixels, offset, BytesPerPixel - 1);
            }
        }
    }

    /// <summary>Copies the source onto the canvas with its top-left corner at the given position.</summary>
    internal static void Paste(BarcodeImage canvas, BarcodeImage source, int left, int top)
    {
        for (int y = 0; y < source.Height; y++)
        {
            int sourceStart = y * source.Width * BytesPerPixel;
            int targetStart = (((top + y) * canvas.Width) + left) * BytesPerPixel;
            Array.Copy(source.Bgra32Pixels, sourceStart, canvas.Bgra32Pixels, targetStart, source.Width * BytesPerPixel);
        }
    }

    private static BarcodeImage ToBgra(int width, int height, byte[] raw)
    {
        int stride = width * BytesPerPixel;
        byte[] pixels = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            int rowStart = y * (stride + 1);
            Assert.Equal(FilterNone, raw[rowStart]);
            for (int x = 0; x < width; x++)
            {
                int source = rowStart + 1 + (x * BytesPerPixel);
                int target = (y * stride) + (x * BytesPerPixel);
                pixels[target] = raw[source + 2];
                pixels[target + 1] = raw[source + 1];
                pixels[target + 2] = raw[source];
                pixels[target + 3] = raw[source + 3];
            }
        }

        return new BarcodeImage(width, height, pixels);
    }
}
