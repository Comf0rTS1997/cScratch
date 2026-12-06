using Windows.ApplicationModel.DataTransfer;

namespace cScratch.FileDrop;

/// <summary>Tells a drop of files from the other data a drag can carry.</summary>
internal static class FileDropFormats
{
    /// <summary>True when the drag holds files or folders and neither text nor a bitmap, because those two win over files.</summary>
    public static bool IsFileDrag(DataPackageView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Contains(StandardDataFormats.StorageItems)
            && !view.Contains(StandardDataFormats.Text)
            && !view.Contains(StandardDataFormats.Bitmap);
    }
}
