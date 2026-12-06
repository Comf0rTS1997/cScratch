using System.Buffers.Binary;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;

namespace cScratch.Tools;

/// <summary>Turns PNG bytes into the WinRT streams and bitmaps the clipboard and Image controls need.</summary>
public static class ToolPng
{
    // The 8-byte signature, the IHDR chunk length and type, then the width and height as big-endian integers.
    private const int WidthOffset = 16;
    private const int HeightOffset = 20;
    private const int HeaderLength = 24;

    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static async Task<InMemoryRandomAccessStream> ToStreamAsync(byte[] png)
    {
        ArgumentNullException.ThrowIfNull(png);
        InMemoryRandomAccessStream stream = new();
        await stream.WriteAsync(png.AsBuffer());
        stream.Seek(0);
        return stream;
    }

    /// <summary>Decodes the PNG on the UI thread, which BitmapImage requires; an image wider than maxDisplayWidth is decoded at that width with its shape kept.</summary>
    public static async Task<BitmapImage> ToBitmapAsync(byte[] png, int maxDisplayWidth)
    {
        (int width, _) = ReadSize(png);
        using InMemoryRandomAccessStream stream = await ToStreamAsync(png);
        BitmapImage bitmap = new();
        if (width > maxDisplayWidth)
        {
            // Giving only the width lets the decoder derive the height, so wide 1D codes are not squashed.
            bitmap.DecodePixelType = DecodePixelType.Logical;
            bitmap.DecodePixelWidth = maxDisplayWidth;
        }

        await bitmap.SetSourceAsync(stream);
        return bitmap;
    }

    /// <summary>Reads the image size from the PNG header without decoding the pixels.</summary>
    public static (int Width, int Height) ReadSize(byte[] png)
    {
        ArgumentNullException.ThrowIfNull(png);
        if (png.Length < HeaderLength || !png.AsSpan(0, Signature.Length).SequenceEqual(Signature))
        {
            throw new ArgumentException("The data is not a PNG image.", nameof(png));
        }

        int width = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(WidthOffset));
        int height = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(HeightOffset));
        return (width, height);
    }
}
