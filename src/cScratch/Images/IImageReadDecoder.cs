namespace cScratch.Images;

/// <summary>Decodes an image file to raw pixels.</summary>
public interface IImageReadDecoder
{
    /// <summary>Shrinks very large images to a size that is safe to hold in memory; throws ImageReadException when Windows cannot decode the file.</summary>
    Task<ImageReadPixels> DecodeAsync(byte[] encodedBytes, CancellationToken cancellationToken);
}
