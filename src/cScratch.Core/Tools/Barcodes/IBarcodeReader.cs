namespace cScratch.Core.Tools.Barcodes;

/// <summary>Finds and decodes barcodes in an image.</summary>
public interface IBarcodeReader
{
    IReadOnlyList<BarcodeReadResult> Read(BarcodeImage image, CancellationToken cancellationToken);
}
