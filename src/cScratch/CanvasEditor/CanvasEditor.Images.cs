using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using cScratch.Core.Editing;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Storage.Streams;
using Windows.System;

namespace cScratch.Editor;

/// <summary>Inline images: an image is one object marker in the text, sized by the layout, drawn over the text and selected by a click.</summary>
public sealed partial class CanvasEditor
{
    private readonly CanvasEditorImageCatalog imageCatalog = new();

    // Created by InitializeImages, which the constructor always calls.
    private CanvasEditorImageBitmaps imageBitmaps = null!;

    partial void InitializeImages()
    {
        imageBitmaps = new CanvasEditorImageBitmaps(GuardAsync, Surface.Invalidate);
        document.Binder = imageCatalog.Binder;
        measurer.ObjectSizer = ImageGetObjectSize;
        DocumentChanged += OnImageDocumentChanged;
        RegisterPointerPressedHandler(OnImagePointerPressed);
    }

    partial void DrawObjectLayer(CanvasEditorFrame frame)
    {
        if (imageCatalog.IsEmpty)
        {
            return;
        }

        new CanvasEditorImagePainter(frame, imageBitmaps, Selection, GetRasterizationScale()).Draw(imageCatalog);
    }

    /// <summary>The image under a point of the drawing surface.</summary>
    private bool ImageTryGetAt(Point surfacePoint, [NotNullWhen(true)] out ScratchEditorImage image)
    {
        image = default!;
        return ImageTryFindMarkerAt(surfacePoint, out int position) && imageCatalog.TryGetImage(position, out image);
    }

    /// <summary>The image that is exactly the selection, or the only one inside it.</summary>
    private bool ImageTryGetSelected([NotNullWhen(true)] out ScratchEditorImage image)
    {
        image = default!;
        EditSelection selection = Selection;
        return !selection.IsEmpty && imageCatalog.TryGetOnly(selection, out image);
    }

    /// <summary>Inserts the images at the caret, replacing the selection, as one undo step, and disposes every stream.</summary>
    private async Task ImageInsertAllAsync(IReadOnlyList<IRandomAccessStream> streams)
    {
        ArgumentNullException.ThrowIfNull(streams);
        IReadOnlyList<CanvasEditorImageEntry> entries = await ImageLoadAllAsync(streams);
        if (entries.Count == 0 || IsEditingSuspended)
        {
            return;
        }

        EditSelection selection = Selection;
        ImageInsertEntries(entries, selection.Start, selection.Length);
    }

    /// <summary>Inserts the images at a document position without replacing anything, as one undo step, and disposes every stream.</summary>
    private async Task ImageInsertAllAtAsync(IReadOnlyList<IRandomAccessStream> streams, int position)
    {
        ArgumentNullException.ThrowIfNull(streams);
        IReadOnlyList<CanvasEditorImageEntry> entries = await ImageLoadAllAsync(streams);
        if (entries.Count == 0 || IsEditingSuspended)
        {
            return;
        }

        ImageInsertEntries(entries, Math.Clamp(position, 0, document.Length), 0);
    }

    private (double Width, double Height)? ImageGetObjectSize(int position)
    {
        if (!imageCatalog.TryGetEntry(position, out CanvasEditorImageEntry? entry))
        {
            return null;
        }

        EditImageSize size = EditImageDisplay.GetDisplaySize(entry.PixelWidth, entry.PixelHeight, layoutMap.Options);
        return (size.Width, size.Height);
    }

    private void OnImageDocumentChanged(object? sender, EditDocumentChangedEventArgs e)
    {
        if (e.Kind == EditDocumentChangeKind.Reset)
        {
            imageCatalog.Rebuild(document.GetText());
            imageBitmaps.Clear();
            return;
        }

        foreach (CanvasEditorImageEntry entry in CanvasEditorImageCatalog.FindRemoved(e.Changes))
        {
            imageBitmaps.Release(entry);
        }
    }

    // A plain left press on an image selects it as one object, so Delete removes it and a drag does not start a text selection.
    private bool OnImagePointerPressed(PointerRoutedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(Surface);
        bool isPlainLeftPress = point.Properties.IsLeftButtonPressed && !IsKeyDown(VirtualKey.Shift) && !IsKeyDown(VirtualKey.Control);
        if (!isPlainLeftPress || !ImageTryFindMarkerAt(point.Position, out int position))
        {
            return false;
        }

        ClearMarks();
        SetCaret(new EditCaret(position, position + 1, false), false);
        return true;
    }

    private bool ImageTryFindMarkerAt(Point surfacePoint, out int position)
    {
        position = -1;
        double y = surfacePoint.Y + scrollY;
        if (imageCatalog.IsEmpty || surfacePoint.X < gutterWidth || y < 0 || y >= layoutMap.TotalHeight)
        {
            return false;
        }

        int paragraph = layoutMap.FindParagraphAt(y);
        EditParagraphLayout layout = layoutMap.GetLayout(paragraph);
        int local = EditImageHit.Find(layout, surfacePoint.X - TextLeft + scrollX, y - layoutMap.GetParagraphTop(paragraph));
        if (local == EditImageHit.NoObject)
        {
            return false;
        }

        position = document.Lines.GetLineStart(paragraph) + local;
        return true;
    }

    private void ImageInsertEntries(IReadOnlyList<CanvasEditorImageEntry> entries, int start, int length)
    {
        EditAttachment[] attachments = new EditAttachment[entries.Count];
        for (int index = 0; index < attachments.Length; index++)
        {
            attachments[index] = new EditAttachment(index, entries[index]);
        }

        string markers = new(EditObjectMarker.Character, entries.Count);
        EditChange insertion = new(start, document.GetText(start, length), markers, Array.Empty<EditAttachment>(), attachments);
        ApplyProgrammatic(new[] { insertion }, EditSelection.Caret(start + entries.Count));
    }

    // All images are decoded before any is inserted, so a failing one leaves the text untouched.
    private async Task<IReadOnlyList<CanvasEditorImageEntry>> ImageLoadAllAsync(IReadOnlyList<IRandomAccessStream> streams)
    {
        try
        {
            List<CanvasEditorImageEntry> entries = new(streams.Count);
            if (IsEditingSuspended)
            {
                return entries;
            }

            foreach (IRandomAccessStream stream in streams)
            {
                entries.Add(await CanvasEditorImageLoader.LoadAsync(stream));
            }

            return entries;
        }
        finally
        {
            foreach (IRandomAccessStream stream in streams)
            {
                stream.Dispose();
            }
        }
    }

    private static async Task<IReadOnlyList<IRandomAccessStream>> ImageOpenClipboardAsync(DataPackageView content)
    {
        try
        {
            return await ScratchEditorImageSource.OpenImagesAsync(content);
        }
        catch (COMException exception)
        {
            throw new InvalidOperationException(ClipboardBusyMessage, exception);
        }
    }
}
