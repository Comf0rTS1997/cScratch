namespace cScratch.Images;

/// <summary>What reading one image found; a problem is set when that kind of reading could not run, and a scale note when the image was shrunk first.</summary>
public sealed record ImageReadOutcome(
    IReadOnlyList<ImageReadBarcode> Barcodes,
    IReadOnlyList<string> TextLines,
    string? BarcodeProblem,
    string? TextProblem,
    string? ScaleNote);
