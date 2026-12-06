using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using cScratch.Core.Tools.Barcodes;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace cScratch.Images;

public sealed class ImageReadDecoder : IImageReadDecoder
{
    // A compressible PNG can hold far more pixels than its file size suggests, and each pixel costs four bytes plus a copy.
    private const long MaxReadPixels = 40_000_000;
    private const int BytesPerPixel = 4;
    private const string DecodeFailedFormat = "Windows couldn't decode this image: {0}";

    public async Task<ImageReadPixels> DecodeAsync(byte[] encodedBytes, CancellationToken cancellationToken)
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

    private static async Task<ImageReadPixels> DecodeCoreAsync(byte[] encodedBytes, CancellationToken cancellationToken)
    {
        using InMemoryRandomAccessStream stream = new();
        await stream.WriteAsync(encodedBytes.AsBuffer()).AsTask(cancellationToken).ConfigureAwait(false);
        stream.Seek(0);
        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(stream).AsTask(cancellationToken).ConfigureAwait(false);
        int sourceWidth = (int)decoder.OrientedPixelWidth;
        int sourceHeight = (int)decoder.OrientedPixelHeight;
        (int width, int height) = ImageReadPixelScaler.FitPixelCount(sourceWidth, sourceHeight, MaxReadPixels);
        using SoftwareBitmap bitmap = await DecodeBitmapAsync(decoder, width, height, cancellationToken).ConfigureAwait(false);
        byte[] pixels = new byte[bitmap.PixelWidth * bitmap.PixelHeight * BytesPerPixel];
        bitmap.CopyToBuffer(pixels.AsBuffer());
        return new ImageReadPixels(new BarcodeImage(bitmap.PixelWidth, bitmap.PixelHeight, pixels), sourceWidth, sourceHeight);
    }

    private static async Task<SoftwareBitmap> DecodeBitmapAsync(BitmapDecoder decoder, int width, int height, CancellationToken cancellationToken)
    {
        bool isScaled = width != decoder.OrientedPixelWidth || height != decoder.OrientedPixelHeight;
        if (!isScaled)
        {
            return await GetBitmapAsync(decoder, new BitmapTransform(), cancellationToken).ConfigureAwait(false);
        }

        // Windows does not say whether the scaled size applies before or after the EXIF turn, so try the size as stored and check the result.
        bool isQuarterTurned = decoder.OrientedPixelWidth != decoder.PixelWidth;
        BitmapTransform asStored = isQuarterTurned ? CreateScaling(height, width) : CreateScaling(width, height);
        SoftwareBitmap bitmap = await GetBitmapAsync(decoder, asStored, cancellationToken).ConfigureAwait(false);
        if (!isQuarterTurned || (bitmap.PixelWidth == width && bitmap.PixelHeight == height))
        {
            return bitmap;
        }

        bitmap.Dispose();
        return await GetBitmapAsync(decoder, CreateScaling(width, height), cancellationToken).ConfigureAwait(false);
    }

    private static BitmapTransform CreateScaling(int width, int height)
    {
        return new BitmapTransform
        {
            ScaledWidth = (uint)width,
            ScaledHeight = (uint)height,
            InterpolationMode = BitmapInterpolationMode.Fant
        };
    }

    private static async Task<SoftwareBitmap> GetBitmapAsync(BitmapDecoder decoder, BitmapTransform transform, CancellationToken cancellationToken)
    {
        return await decoder
            .GetSoftwareBitmapAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Premultiplied,
                transform,
                ExifOrientationMode.RespectExifOrientation,
                ColorManagementMode.DoNotColorManage)
            .AsTask(cancellationToken)
            .ConfigureAwait(false);
    }
}
