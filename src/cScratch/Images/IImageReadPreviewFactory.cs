using Microsoft.UI.Xaml.Media;

namespace cScratch.Images;

/// <summary>Creates the small preview shown for an image; call it on the UI thread.</summary>
public interface IImageReadPreviewFactory
{
    Task<ImageSource> CreateAsync(byte[] encodedBytes, int pixelWidth);
}
