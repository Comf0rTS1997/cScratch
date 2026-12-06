using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Hashing;
using System.Text;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>A minimal PNG writer for 8-bit RGBA images, so no imaging library is needed.</summary>
internal static class BarcodePngEncoder
{
    private const int BytesPerPixel = 4;
    private const byte BitDepth = 8;
    private const byte ColorTypeRgba = 6;
    private const byte CompressionMethodDeflate = 0;
    private const byte FilterMethodAdaptive = 0;
    private const byte InterlaceNone = 0;
    private const byte FilterNone = 0;
    private const int HeaderLength = 13;
    private const int UInt32Length = 4;

    private static readonly byte[] signature = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a];
    private static readonly byte[] headerType = Encoding.ASCII.GetBytes("IHDR");
    private static readonly byte[] dataType = Encoding.ASCII.GetBytes("IDAT");
    private static readonly byte[] endType = Encoding.ASCII.GetBytes("IEND");

    /// <summary>Encodes row-major RGBA bytes, four per pixel, as a PNG file.</summary>
    internal static byte[] Encode(int width, int height, ReadOnlySpan<byte> rgbaPixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        int stride = width * BytesPerPixel;
        if (rgbaPixels.Length != stride * height)
        {
            throw new ArgumentException("The pixel buffer does not match the image size.", nameof(rgbaPixels));
        }

        using var output = new MemoryStream();
        output.Write(signature);
        WriteChunk(output, headerType, CreateHeader(width, height));
        WriteChunk(output, dataType, Compress(height, stride, rgbaPixels));
        WriteChunk(output, endType, ReadOnlySpan<byte>.Empty);
        return output.ToArray();
    }

    private static byte[] CreateHeader(int width, int height)
    {
        byte[] header = new byte[HeaderLength];
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0, UInt32Length), (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(UInt32Length, UInt32Length), (uint)height);
        header[8] = BitDepth;
        header[9] = ColorTypeRgba;
        header[10] = CompressionMethodDeflate;
        header[11] = FilterMethodAdaptive;
        header[12] = InterlaceNone;
        return header;
    }

    private static byte[] Compress(int height, int stride, ReadOnlySpan<byte> rgbaPixels)
    {
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, true))
        {
            for (int row = 0; row < height; row++)
            {
                zlib.WriteByte(FilterNone);
                zlib.Write(rgbaPixels.Slice(row * stride, stride));
            }
        }

        return compressed.ToArray();
    }

    private static void WriteChunk(Stream output, byte[] type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[UInt32Length];
        BinaryPrimitives.WriteUInt32BigEndian(number, (uint)data.Length);
        output.Write(number);
        output.Write(type);
        output.Write(data);

        var crc = new Crc32();
        crc.Append(type);
        crc.Append(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, crc.GetCurrentHashAsUInt32());
        output.Write(number);
    }
}
