using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using cScratch.Core.Tools.Barcodes;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace cScratch.Images;

/// <summary>Windows OCR with the profile languages of the user; it runs locally and never touches the network.</summary>
public sealed class ImageReadOcr : IImageReadOcr
{
    private const string NoLanguageMessage = "Windows has no OCR language installed for your languages. Add a language that supports text recognition under Settings > Time & language > Language & region, then read the image again.";
    private const string RecognitionFailedFormat = "Windows couldn't recognize text in this image: {0}";

    public async Task<IReadOnlyList<string>> RecognizeAsync(BarcodeImage image, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(image);
        try
        {
            return await Task.Run(() => RecognizeCoreAsync(image, cancellationToken), cancellationToken);
        }
        catch (COMException exception)
        {
            throw new ImageReadException(string.Format(CultureInfo.CurrentCulture, RecognitionFailedFormat, exception.Message), exception);
        }
    }

    private static async Task<IReadOnlyList<string>> RecognizeCoreAsync(BarcodeImage image, CancellationToken cancellationToken)
    {
        OcrEngine engine = OcrEngine.TryCreateFromUserProfileLanguages() ?? throw new ImageReadException(NoLanguageMessage);
        int largestSupported = (int)Math.Min(OcrEngine.MaxImageDimension, int.MaxValue);
        BarcodeImage fitted = ImageReadPixelScaler.FitWithin(image, largestSupported);

        // OCR ignores alpha, so transparent areas would turn black and swallow dark text.
        BarcodeImage opaque = ImageReadPixelCompositor.OverWhite(fitted);
        using SoftwareBitmap bitmap = SoftwareBitmap.CreateCopyFromBuffer(
            opaque.Bgra32Pixels.AsBuffer(),
            BitmapPixelFormat.Bgra8,
            opaque.Width,
            opaque.Height,
            BitmapAlphaMode.Premultiplied);
        OcrResult result = await engine.RecognizeAsync(bitmap).AsTask(cancellationToken).ConfigureAwait(false);
        return [.. result.Lines.Select(line => line.Text).Where(text => !string.IsNullOrWhiteSpace(text))];
    }
}
