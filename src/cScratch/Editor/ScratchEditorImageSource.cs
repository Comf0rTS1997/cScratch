using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Streams;

namespace cScratch.Editor;

/// <summary>Finds the images in clipboard and drag data: a bitmap, or files whose content type says they are images.</summary>
internal static class ScratchEditorImageSource
{
    private const string ImageContentTypePrefix = "image/";

    /// <summary>Quick check without opening anything; text wins, so a copied table or link never turns into an image.</summary>
    public static bool MayCarryImages(DataPackageView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return !view.Contains(StandardDataFormats.Text) && (view.Contains(StandardDataFormats.Bitmap) || view.Contains(StandardDataFormats.StorageItems));
    }

    /// <summary>Whether the content type of the file says it is an image.</summary>
    public static bool IsImageFile(IStorageFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return file.ContentType.StartsWith(ImageContentTypePrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Opens every image in the data; the caller disposes the streams.</summary>
    public static async Task<IReadOnlyList<IRandomAccessStream>> OpenImagesAsync(DataPackageView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        List<IRandomAccessStream> streams = [];
        if (view.Contains(StandardDataFormats.Bitmap))
        {
            RandomAccessStreamReference bitmap = await view.GetBitmapAsync();
            streams.Add(await bitmap.OpenReadAsync());
            return streams;
        }

        if (view.Contains(StandardDataFormats.StorageItems))
        {
            foreach (IStorageFile file in await GetImageFilesAsync(view))
            {
                streams.Add(await file.OpenReadAsync());
            }
        }

        return streams;
    }

    private static async Task<IReadOnlyList<IStorageFile>> GetImageFilesAsync(DataPackageView view)
    {
        IReadOnlyList<IStorageItem> items = await view.GetStorageItemsAsync();
        return items
            .OfType<IStorageFile>()
            .Where(IsImageFile)
            .ToArray();
    }
}
