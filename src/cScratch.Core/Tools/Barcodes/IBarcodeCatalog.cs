namespace cScratch.Core.Tools.Barcodes;

/// <summary>The symbologies the barcode tool offers.</summary>
public interface IBarcodeCatalog
{
    IReadOnlyList<BarcodeFormatDescriptor> Formats { get; }

    BarcodeFormatDescriptor Get(BarcodeFormat format);
}
