using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace cScratch.Editor;

/// <summary>Turns an image stream into an editor image: decodes it, keeps PNG and JPEG bytes as they are, converts everything else to PNG.</summary>
internal static class CanvasEditorImageLoader
{
    /// <summary>Upper bound for one image, so a huge file cannot exhaust memory while it is copied and re-encoded.</summary>
    private const ulong MaxImageBytes = 64UL * 1024 * 1024;

    /// <summary>Upper bound for the decoded size, so a huge picture cannot exhaust memory when it is decoded for drawing.</summary>
    private const ulong MaxImagePixels = 40_000_000UL;

    private const string TooLargeMessage = "The image is larger than 64 MB, so it wasn't inserted.";
    private const string TooManyPixelsMessage = "The image has more than 40 million pixels, so it wasn't inserted.";
    private const string UnreadableMessage = "The image couldn't be read; its format may not be supported.";

    public static async Task<CanvasEditorImageEntry> LoadAsync(IRandomAccessStream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        byte[] original = await ReadBytesAsync(source);
        try
        {
            BitmapDecoder decoder = await DecodeAsync(original);
            if ((ulong)decoder.PixelWidth * decoder.PixelHeight > MaxImagePixels)
            {
                throw new InvalidOperationException(TooManyPixelsMessage);
            }

            byte[] encoded = IsKeptFormat(decoder) ? original : await EncodeAsPngAsync(decoder);
            return new CanvasEditorImageEntry(encoded, checked((int)decoder.PixelWidth), checked((int)decoder.PixelHeight));
        }
        catch (COMException exception)
        {
            throw new InvalidOperationException(UnreadableMessage, exception);
        }
    }

    private static bool IsKeptFormat(BitmapDecoder decoder)
    {
        Guid codec = decoder.DecoderInformation.CodecId;
        return codec == BitmapDecoder.PngDecoderId || codec == BitmapDecoder.JpegDecoderId;
    }

    private static async Task<byte[]> ReadBytesAsync(IRandomAccessStream source)
    {
        if (source.Size > MaxImageBytes)
        {
            throw new InvalidOperationException(TooLargeMessage);
        }

        byte[] bytes = new byte[source.Size];
        using DataReader reader = new(source.GetInputStreamAt(0));
        await reader.LoadAsync((uint)bytes.Length);
        reader.ReadBytes(bytes);
        reader.DetachStream();
        return bytes;
    }

    private static async Task<BitmapDecoder> DecodeAsync(byte[] bytes)
    {
        // The decoder reads from the stream until it is done with the image, so the stream must stay open.
        InMemoryRandomAccessStream stream = new();
        await stream.WriteAsync(bytes.AsBuffer());
        await stream.FlushAsync();
        stream.Seek(0);
        return await BitmapDecoder.CreateAsync(stream);
    }

    private static async Task<byte[]> EncodeAsPngAsync(BitmapDecoder decoder)
    {
        using SoftwareBitmap bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        using InMemoryRandomAccessStream pngStream = new();
        BitmapEncoder encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, pngStream);
        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();
        return await ReadBytesAsync(pngStream);
    }
}
