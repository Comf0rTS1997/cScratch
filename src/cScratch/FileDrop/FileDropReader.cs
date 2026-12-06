using cScratch.Core.FileDrop;
using cScratch.Editor;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;

namespace cScratch.FileDrop;

/// <summary>Reads dropped files through their read-only streams.</summary>
public sealed class FileDropReader : IFileDropReader
{
    private const string EndedEarlyMessage = "The file ended before it was read completely.";

    private readonly FileDropDecoder decoder;

    public FileDropReader(FileDropDecoder decoder)
    {
        ArgumentNullException.ThrowIfNull(decoder);
        this.decoder = decoder;
    }

    public async Task<FileDropKind> ClassifyAsync(DataPackageView view)
    {
        ArgumentNullException.ThrowIfNull(view);

        // Text and bitmaps win over files, the same way they do for the image drop.
        if (view.Contains(StandardDataFormats.Text))
        {
            return FileDropKind.None;
        }

        if (view.Contains(StandardDataFormats.Bitmap))
        {
            return FileDropKind.Images;
        }

        return FileDropFormats.IsFileDrag(view) ? await ClassifyFilesAsync(view) : FileDropKind.None;
    }

    public async Task<string> ReadTextAsync(DataPackageView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        IReadOnlyList<IStorageItem> items = await view.GetStorageItemsAsync();
        FileDropTextJoiner joiner = new(FileDropLimits.MaxJoinedCharacters);
        foreach (IStorageFile file in items.OfType<IStorageFile>())
        {
            string? text = await ReadFileTextAsync(file);
            if (text is not null && !joiner.TryAppend(text))
            {
                break;
            }
        }

        return joiner.Text;
    }

    private static async Task<bool> IsOverLimitAsync(IStorageFile file)
    {
        BasicProperties properties = await file.GetBasicPropertiesAsync();
        return properties.Size > FileDropLimits.MaxFileBytes;
    }

    private static async Task<byte[]> ReadPrefixAsync(IRandomAccessStream stream, ulong length)
    {
        uint wanted = (uint)Math.Min(stream.Size, length);
        if (wanted == 0)
        {
            return [];
        }

        using DataReader reader = new(stream.GetInputStreamAt(0));
        uint loaded = await reader.LoadAsync(wanted);
        byte[] bytes = new byte[loaded];
        reader.ReadBytes(bytes);
        reader.DetachStream();
        return bytes;
    }

    private async Task<FileDropKind> ClassifyFilesAsync(DataPackageView view)
    {
        IReadOnlyList<IStorageItem> items = await view.GetStorageItemsAsync();
        IStorageFile[] files = [.. items.OfType<IStorageFile>()];
        if (files.Any(ScratchEditorImageSource.IsImageFile))
        {
            return FileDropKind.Images;
        }

        foreach (IStorageFile file in files)
        {
            if (await IsWithinLimitSafelyAsync(file))
            {
                return FileDropKind.Files;
            }
        }

        return FileDropKind.None;
    }

    private async Task<bool> IsWithinLimitSafelyAsync(IStorageFile file)
    {
        try
        {
            return !await IsOverLimitAsync(file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // This runs while the drag is over the editor, so a file whose size cannot be read just does not count here; the drop reports a read failure.
            return false;
        }
    }

    private async Task<string?> ReadFileTextAsync(IStorageFile file)
    {
        // A file over the limit is turned down by its size alone, so it is never opened, which could download a cloud file.
        if (await IsOverLimitAsync(file))
        {
            return null;
        }

        using IRandomAccessStreamWithContentType stream = await file.OpenReadAsync();
        if (stream.Size > FileDropLimits.MaxFileBytes)
        {
            return null;
        }

        byte[] bytes = await ReadPrefixAsync(stream, stream.Size);
        if ((ulong)bytes.Length != stream.Size)
        {
            throw new EndOfStreamException(EndedEarlyMessage);
        }

        return decoder.Decode(bytes);
    }
}
