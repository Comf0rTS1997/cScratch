using System.Buffers.Binary;
using System.IO.Hashing;
using System.Text;
using cScratch.Core.Tools.Barcodes;

namespace cScratch.Tests.Tools.Barcodes;

public sealed class BarcodePngEncoderTests
{
    private const int Width = 7;
    private const int Height = 5;
    private const int RandomSeed = 7;
    private const int ChunkHeaderLength = 8;
    private const int ChunkCrcLength = 4;
    private const int UInt32Length = 4;
    private const int BitDepthOffset = 24;
    private const int ColorTypeOffset = 25;
    private const byte BitDepth = 8;
    private const byte ColorTypeRgba = 6;

    [Fact]
    public void Encode_StartsWithThePngSignature()
    {
        byte[] png = BarcodePngEncoder.Encode(Width, Height, RandomPixels());

        Assert.Equal(BarcodeTestImages.PngSignature, png[..BarcodeTestImages.SignatureLength]);
    }

    [Fact]
    public void Encode_WritesTheDimensionsAndColorTypeIntoTheHeader()
    {
        byte[] png = BarcodePngEncoder.Encode(Width, Height, RandomPixels());

        Assert.Equal(Width, (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(BarcodeTestImages.WidthOffset, UInt32Length)));
        Assert.Equal(Height, (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(BarcodeTestImages.HeightOffset, UInt32Length)));
        Assert.Equal(BitDepth, png[BitDepthOffset]);
        Assert.Equal(ColorTypeRgba, png[ColorTypeOffset]);
    }

    [Fact]
    public void Encode_EveryChunkHasAValidCrcAndTheFileEndsWithIend()
    {
        byte[] png = BarcodePngEncoder.Encode(Width, Height, RandomPixels());

        var types = new List<string>();
        int offset = BarcodeTestImages.SignatureLength;
        while (offset < png.Length)
        {
            int length = (int)BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset, UInt32Length));
            ReadOnlySpan<byte> typeAndData = png.AsSpan(offset + UInt32Length, UInt32Length + length);
            uint stored = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset + ChunkHeaderLength + length, ChunkCrcLength));

            Assert.Equal(Crc32.HashToUInt32(typeAndData), stored);
            types.Add(Encoding.ASCII.GetString(typeAndData[..UInt32Length]));
            offset += ChunkHeaderLength + length + ChunkCrcLength;
        }

        Assert.Equal(png.Length, offset);
        Assert.Equal("IHDR", types[0]);
        Assert.Equal("IEND", types[^1]);
        Assert.Contains("IDAT", types);
    }

    [Fact]
    public void Encode_PixelsSurviveADecodeRoundTrip()
    {
        byte[] rgba = RandomPixels();

        BarcodeImage decoded = BarcodeTestImages.DecodePng(BarcodePngEncoder.Encode(Width, Height, rgba));

        Assert.Equal(Width, decoded.Width);
        Assert.Equal(Height, decoded.Height);
        for (int pixel = 0; pixel < Width * Height; pixel++)
        {
            int offset = pixel * BarcodeTestImages.BytesPerPixel;
            Assert.Equal(rgba[offset], decoded.Bgra32Pixels[offset + 2]);
            Assert.Equal(rgba[offset + 1], decoded.Bgra32Pixels[offset + 1]);
            Assert.Equal(rgba[offset + 2], decoded.Bgra32Pixels[offset]);
            Assert.Equal(rgba[offset + 3], decoded.Bgra32Pixels[offset + 3]);
        }
    }

    [Fact]
    public void Encode_BufferOfTheWrongSize_Throws()
    {
        Assert.Throws<ArgumentException>(() => BarcodePngEncoder.Encode(Width, Height, new byte[Width * Height]));
    }

    [Theory]
    [InlineData(0, Height)]
    [InlineData(Width, 0)]
    public void Encode_EmptyImage_Throws(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BarcodePngEncoder.Encode(width, height, new byte[width * height * BarcodeTestImages.BytesPerPixel]));
    }

    private static byte[] RandomPixels()
    {
        byte[] pixels = new byte[Width * Height * BarcodeTestImages.BytesPerPixel];
        new Random(RandomSeed).NextBytes(pixels);
        return pixels;
    }
}
