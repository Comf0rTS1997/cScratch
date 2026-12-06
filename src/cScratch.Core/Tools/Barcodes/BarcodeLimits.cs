namespace cScratch.Core.Tools.Barcodes;

/// <summary>The accepted ranges for the size options of a generated barcode.</summary>
public static class BarcodeLimits
{
    public const int MinModuleSize = 1;
    public const int MaxModuleSize = 64;
    public const int MinMargin = 0;
    public const int MaxMargin = 32;
    public const int MinLinearHeight = 8;
    public const int MaxLinearHeight = 1024;
    public const int MinImageSide = 16;
    public const int MaxImageSide = 4096;
}
