namespace cScratch.Core.Tools.Barcodes;

/// <summary>Renders barcodes as PNG or SVG.</summary>
public interface IBarcodeGenerator
{
    /// <summary>Lists what is wrong with the request; empty when it can be generated.</summary>
    IReadOnlyList<string> Validate(BarcodeGenerateRequest request);

    byte[] GeneratePng(BarcodeGenerateRequest request);

    string GenerateSvg(BarcodeGenerateRequest request);
}
