using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using cScratch.Core.Tools.Colors;
using cScratch.Images;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace cScratch.Tools;

public sealed class ColorPickDecoder : IColorPickDecoder
{
    // Picking needs every pixel, so an image above this is refused instead of shrunk, and each pixel costs four bytes.
    private const long MaxPixels = 40_000_000;
    private const string DecodeFailedFormat = "Windows couldn't decode this image: {0}";
    private const string TooLargeFormat = "This image is {0:N0} × {1:N0} pixels, which is too large to pick a color from.";

    public async Task<ColorPickBitmap> DecodeAsync(byte[] encodedBytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(encodedBytes);
        try
        {
            // Decoding a large photo takes long enough that it must not run on the UI thread.
            return await Task.Run(() => DecodeCoreAsync(encodedBytes, cancellationToken), cancellationToken);
        }
        catch (COMException exception)
        {
            throw new ImageReadException(string.Format(CultureInfo.CurrentCulture, DecodeFailedFormat, exception.Message), exception);
        }
    }

    private static async Task<ColorPickBitmap> DecodeCoreAsync(byte[] encodedBytes, CancellationToken cancellationToken)
    {
        using InMemoryRandomAccessStream stream = new();
        await stream.WriteAsync(encodedBytes.AsBuffer()).AsTask(cancellationToken).ConfigureAwait(false);
        stream.Seek(0);
        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(stream).AsTask(cancellationToken).ConfigureAwait(false);
        int width = (int)decoder.OrientedPixelWidth;
        int height = (int)decoder.OrientedPixelHeight;
        if ((long)width * height > MaxPixels)
        {
            throw new ImageReadException(string.Format(CultureInfo.CurrentCulture, TooLargeFormat, width, height));
        }

        // Straight alpha, because a premultiplied pixel with a low alpha has already lost most of its color.
        PixelDataProvider data = await decoder
            .GetPixelDataAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Straight,
                new BitmapTransform(),
                ExifOrientationMode.RespectExifOrientation,
                ColorManagementMode.DoNotColorManage)
            .AsTask(cancellationToken)
            .ConfigureAwait(false);
        return new ColorPickBitmap(width, height, data.DetachPixelData());
    }
}
