using System.Globalization;
using cScratch.Core.Tools.Barcodes;

namespace cScratch.Images;

public sealed class ImageReadPipeline : IImageReadPipeline
{
    private const string ScaleNoteFormat = "Shrunk from {0:N0} × {1:N0} to {2:N0} × {3:N0} pixels for reading, because the image is very large.";

    private readonly IImageReadDecoder decoder;
    private readonly IBarcodeReader barcodeReader;
    private readonly IBarcodeCatalog barcodeCatalog;
    private readonly IImageReadOcr ocr;

    public ImageReadPipeline(IImageReadDecoder decoder, IBarcodeReader barcodeReader, IBarcodeCatalog barcodeCatalog, IImageReadOcr ocr)
    {
        this.decoder = decoder;
        this.barcodeReader = barcodeReader;
        this.barcodeCatalog = barcodeCatalog;
        this.ocr = ocr;
    }

    public async Task<ImageReadOutcome> ReadAsync(byte[] encodedBytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(encodedBytes);
        ImageReadPixels pixels = await decoder.DecodeAsync(encodedBytes, cancellationToken);
        BarcodeImage image = pixels.Image;

        // Both readers only look at the pixels, so they run side by side.
        Task<(IReadOnlyList<ImageReadBarcode> Barcodes, string? Problem)> barcodes = ReadBarcodesAsync(image, cancellationToken);
        Task<(IReadOnlyList<string> Lines, string? Problem)> text = ReadTextAsync(image, cancellationToken);
        await Task.WhenAll(barcodes, text);

        (IReadOnlyList<ImageReadBarcode> foundBarcodes, string? barcodeProblem) = barcodes.Result;
        (IReadOnlyList<string> lines, string? textProblem) = text.Result;
        return new ImageReadOutcome(foundBarcodes, lines, barcodeProblem, textProblem, DescribeScaling(pixels));
    }

    private static string? DescribeScaling(ImageReadPixels pixels)
    {
        if (!pixels.WasScaled)
        {
            return null;
        }

        return string.Format(CultureInfo.CurrentCulture, ScaleNoteFormat, pixels.SourceWidth, pixels.SourceHeight, pixels.Image.Width, pixels.Image.Height);
    }

    private async Task<(IReadOnlyList<ImageReadBarcode> Barcodes, string? Problem)> ReadBarcodesAsync(BarcodeImage image, CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<BarcodeReadResult> results = await Task.Run(() => barcodeReader.Read(image, cancellationToken), cancellationToken);

            // A code that shows up twice in one image is still one finding.
            ImageReadBarcode[] found =
            [
                .. results
                    .Where(result => result.Text.Length > 0)
                    .Select(result => new ImageReadBarcode(barcodeCatalog.Get(result.Format).DisplayName, result.Text))
                    .Distinct()
            ];
            return (found, null);
        }
        catch (BarcodeException exception)
        {
            return ([], exception.Message);
        }
    }

    private async Task<(IReadOnlyList<string> Lines, string? Problem)> ReadTextAsync(BarcodeImage image, CancellationToken cancellationToken)
    {
        try
        {
            return (await ocr.RecognizeAsync(image, cancellationToken), null);
        }
        catch (ImageReadException exception)
        {
            return ([], exception.Message);
        }
    }
}
