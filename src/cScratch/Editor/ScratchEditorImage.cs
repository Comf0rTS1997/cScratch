namespace cScratch.Editor;

/// <summary>An image embedded in the document: its text position, pixel size and encoded file bytes.</summary>
public sealed record ScratchEditorImage(int Position, int PixelWidth, int PixelHeight, byte[] EncodedBytes);
