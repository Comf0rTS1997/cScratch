using Windows.ApplicationModel.DataTransfer;

namespace cScratch.FileDrop;

/// <summary>Reads what a drag from File Explorer carries, without ever writing to it.</summary>
public interface IFileDropReader
{
    /// <summary>Tells what the drag offers the editor; only file sizes are looked at, never content, and any image file makes it images.</summary>
    Task<FileDropKind> ClassifyAsync(DataPackageView view);

    /// <summary>Reads and decodes every file of the drop within the size limit and joins them in drop order; folders are skipped and a file that cannot be read throws.</summary>
    Task<string> ReadTextAsync(DataPackageView view);
}
