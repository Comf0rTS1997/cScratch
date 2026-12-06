namespace cScratch.Core.Tools.Barcodes;

/// <summary>One barcode found in an image, with its decoded text and corner or bar positions.</summary>
public sealed record BarcodeReadResult(BarcodeFormat Format, string Text, IReadOnlyList<BarcodePoint> Points);
