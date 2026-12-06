namespace cScratch.Images;

/// <summary>Decodes an image and finds the barcodes and the text in it.</summary>
public interface IImageReadPipeline
{
    /// <summary>Throws ImageReadException when the file cannot be decoded.</summary>
    Task<ImageReadOutcome> ReadAsync(byte[] encodedBytes, CancellationToken cancellationToken);
}
