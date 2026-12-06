using Windows.Storage.Streams;

namespace cScratch.Services;

/// <summary>Asks the user to choose an image file.</summary>
public interface IImageFilePicker
{
    /// <summary>Returns the opened image stream, which the caller disposes, or null when the user cancels.</summary>
    Task<IRandomAccessStream?> PickImageAsync();
}
