using cScratch.Core.Tools.Barcodes;

namespace cScratch.Images;

/// <summary>Decoded pixels plus the size the image had before it was shrunk for reading.</summary>
public sealed record ImageReadPixels(BarcodeImage Image, int SourceWidth, int SourceHeight)
{
    public bool WasScaled => Image.Width != SourceWidth || Image.Height != SourceHeight;
}
