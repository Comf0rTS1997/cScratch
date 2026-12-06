namespace cScratch.Core.Tools.Barcodes;

/// <summary>How much redundancy a symbology that supports it adds to survive damage.</summary>
public enum BarcodeErrorCorrection
{
    Low,
    Medium,
    Quartile,
    High
}
