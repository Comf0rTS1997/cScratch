namespace cScratch.Core.Tools.Barcodes;

/// <summary>What the barcode tool knows about one symbology: its name, shape, abilities and input rule.</summary>
public sealed record BarcodeFormatDescriptor(
    BarcodeFormat Format,
    string DisplayName,
    BarcodeDimension Dimension,
    bool CanGenerate,
    bool CanRead,
    string InputRule);
