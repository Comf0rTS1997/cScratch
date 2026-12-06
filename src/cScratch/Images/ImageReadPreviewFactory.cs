using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;

namespace cScratch.Images;

public sealed class ImageReadPreviewFactory : IImageReadPreviewFactory
{
    // Wide enough for the workbench panel on a high-DPI display, small enough that a photo is never decoded in full.
    private const int MaxDecodePixelWidth = 640;

    public async Task<ImageSource> CreateAsync(byte[] encodedBytes, int pixelWidth)
    {
        ArgumentNullException.ThrowIfNull(encodedBytes);
        using InMemoryRandomAccessStream stream = new();
        await stream.WriteAsync(encodedBytes.AsBuffer());
        stream.Seek(0);
        BitmapImage preview = new() { DecodePixelType = DecodePixelType.Physical };
        if (pixelWidth > 0)
        {
            preview.DecodePixelWidth = Math.Min(pixelWidth, MaxDecodePixelWidth);
        }

        await preview.SetSourceAsync(stream);
        return preview;
    }
}
