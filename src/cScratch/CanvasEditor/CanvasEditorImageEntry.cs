using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>An image kept for the document and its history: the encoded file bytes and the pixel size.</summary>
internal sealed class CanvasEditorImageEntry : IEditPayload
{
    public CanvasEditorImageEntry(byte[] encodedBytes, int pixelWidth, int pixelHeight)
    {
        ArgumentNullException.ThrowIfNull(encodedBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        EncodedBytes = encodedBytes;
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
    }

    public byte[] EncodedBytes { get; }

    public int PixelWidth { get; }

    public int PixelHeight { get; }

    /// <summary>One character per byte, so large images count against the history limits.</summary>
    public long Weight => EncodedBytes.Length;

    public ScratchEditorImage ToImage(int position)
    {
        return new ScratchEditorImage(position, PixelWidth, PixelHeight, EncodedBytes);
    }
}
