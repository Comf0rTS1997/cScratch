using cScratch.Core.Tools.Colors;

namespace cScratch.Tools;

/// <summary>Decodes an image file to its exact pixels for picking a color.</summary>
public interface IColorPickDecoder
{
    /// <summary>Keeps every pixel as the file stores it, straight alpha and no color management; throws ImageReadException when Windows cannot decode the file or it is too large.</summary>
    Task<ColorPickBitmap> DecodeAsync(byte[] encodedBytes, CancellationToken cancellationToken);
}
