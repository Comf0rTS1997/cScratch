namespace cScratch.Core.Tools.Barcodes;

/// <summary>An RGBA colour for the dark and light parts of a generated barcode.</summary>
public sealed record BarcodeColor(byte R, byte G, byte B, byte A)
{
    public static BarcodeColor Black { get; } = new(byte.MinValue, byte.MinValue, byte.MinValue, byte.MaxValue);

    public static BarcodeColor White { get; } = new(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
}
