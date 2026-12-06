namespace cScratch.Images;

/// <summary>An image could not be read, for a reason the user can act on; the message is fit for the user.</summary>
public sealed class ImageReadException : Exception
{
    public ImageReadException(string message)
        : base(message)
    {
    }

    public ImageReadException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
