namespace cScratch.Core.Tools.Barcodes;

/// <summary>Everything needed to render one barcode; a null image width or height means Auto.</summary>
public sealed record BarcodeGenerateRequest(
    BarcodeFormat Format,
    string Text,
    int ModuleSize,
    int Margin,
    int LinearHeight,
    BarcodeErrorCorrection ErrorCorrection,
    BarcodeColor Dark,
    BarcodeColor Light,
    int? ImageWidth,
    int? ImageHeight)
{
    /// <summary>A request with an automatic image size, drawn from the module size, margin and bar height.</summary>
    public BarcodeGenerateRequest(
        BarcodeFormat format,
        string text,
        int moduleSize,
        int margin,
        int linearHeight,
        BarcodeErrorCorrection errorCorrection,
        BarcodeColor dark,
        BarcodeColor light)
        : this(format, text, moduleSize, margin, linearHeight, errorCorrection, dark, light, null, null)
    {
    }

    /// <summary>True when a chosen image size, not the module size, decides how big a module is drawn.</summary>
    public bool SizeDecidesModuleSize => ImageWidth is not null || (ImageHeight is not null && !IsLinear);

    /// <summary>True when a chosen image height, not the bar height, decides how tall the bars are.</summary>
    public bool SizeDecidesLinearHeight => ImageHeight is not null && IsLinear;

    internal bool HasImageSize => ImageWidth is not null || ImageHeight is not null;

    internal bool IsLinear => BarcodeCatalog.Describe(Format).Dimension == BarcodeDimension.Linear;
}
