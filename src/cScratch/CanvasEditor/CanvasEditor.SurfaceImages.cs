using cScratch.Core.Editing;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Streams;

namespace cScratch.Editor;

/// <summary>The part of IScratchEditorSurface that deals with inline images.</summary>
public sealed partial class CanvasEditor
{
    public event EventHandler<ScratchEditorImage>? ImageReadRequested;

    /// <summary>Returns the images inside the selections, or all images when nothing is selected.</summary>
    public IReadOnlyList<ScratchEditorImage> CaptureImages()
    {
        return imageCatalog.Capture(CaptureSelectionSpans(Selection));
    }

    /// <summary>Returns every image in document order, whatever is selected.</summary>
    public IReadOnlyList<ScratchEditorImage> CaptureAllImages()
    {
        return imageCatalog.Capture(Array.Empty<EditSelection>());
    }

    /// <summary>Does nothing while editing is suspended; otherwise inserts at the caret, replacing the selection, as one undo step.</summary>
    public async Task InsertImageAsync(IRandomAccessStream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (IsEditingSuspended)
        {
            return;
        }

        CanvasEditorImageEntry entry = await CanvasEditorImageLoader.LoadAsync(stream);

        // The editor may have been locked or the selection changed while the image was decoded.
        if (!IsEditingSuspended)
        {
            EditSelection selection = Selection;
            ImageInsertEntries(new[] { entry }, selection.Start, selection.Length);
        }
    }

    /// <summary>Pastes the images on the clipboard when it holds no text, so a copied table never becomes a picture.</summary>
    private async Task PasteObjectsAsync(DataPackageView content)
    {
        if (!ScratchEditorImageSource.MayCarryImages(content))
        {
            return;
        }

        await ImageInsertAllAsync(await ImageOpenClipboardAsync(content));
    }

    private void RaiseImageReadRequested(ScratchEditorImage image)
    {
        ImageReadRequested?.Invoke(this, image);
    }
}
