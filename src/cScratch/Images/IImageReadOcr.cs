using cScratch.Core.Tools.Barcodes;

namespace cScratch.Images;

/// <summary>Recognises printed text in an image on this device, without any network use.</summary>
public interface IImageReadOcr
{
    /// <summary>Returns the lines top to bottom; throws ImageReadException when recognition cannot run, such as with no OCR language installed.</summary>
    Task<IReadOnlyList<string>> RecognizeAsync(BarcodeImage image, CancellationToken cancellationToken);
}
