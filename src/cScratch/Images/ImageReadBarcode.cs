namespace cScratch.Images;

/// <summary>One barcode found in an image: the display name of its symbology and its decoded text.</summary>
public sealed record ImageReadBarcode(string FormatName, string Text);
