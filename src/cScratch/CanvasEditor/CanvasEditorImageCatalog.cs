using System.Diagnostics.CodeAnalysis;
using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>The images of the document by position: tells which image sits where, which ones a selection holds and which ones a change took out.</summary>
internal sealed class CanvasEditorImageCatalog
{
    private readonly EditImageIndex index = new();

    public CanvasEditorImageCatalog()
    {
        Binder = new EditImageBinder(index);
    }

    /// <summary>The binder that keeps the images in step with the text; the document calls it around every change.</summary>
    public IEditChangeBinder Binder { get; }

    public bool IsEmpty => index.Count == 0;

    /// <summary>Number of markers, tracked as images or not.</summary>
    public int Count => index.Count;

    /// <summary>Ordinal of the first marker at or after the position.</summary>
    public int CountBefore(int position)
    {
        return index.CountBefore(position);
    }

    public int GetPosition(int ordinal)
    {
        return index.GetPosition(ordinal);
    }

    /// <summary>The image of the marker, or null for a marker that holds none.</summary>
    public CanvasEditorImageEntry? GetEntry(int ordinal)
    {
        return index.GetPayload(ordinal) as CanvasEditorImageEntry;
    }

    /// <summary>Forgets every image and tracks each marker of the text as a marker without one.</summary>
    public void Rebuild(string text)
    {
        index.Rebuild(text);
    }

    public bool TryGetEntry(int position, [NotNullWhen(true)] out CanvasEditorImageEntry? entry)
    {
        int ordinal = index.FindOrdinal(position);
        entry = ordinal >= 0 ? GetEntry(ordinal) : null;
        return entry is not null;
    }

    public bool TryGetImage(int position, [NotNullWhen(true)] out ScratchEditorImage image)
    {
        image = default!;
        if (!TryGetEntry(position, out CanvasEditorImageEntry? entry))
        {
            return false;
        }

        image = entry.ToImage(position);
        return true;
    }

    /// <summary>The images inside the spans, which must be ascending and not overlap, or every image when there are no spans.</summary>
    public IReadOnlyList<ScratchEditorImage> Capture(IReadOnlyList<EditSelection> spans)
    {
        ArgumentNullException.ThrowIfNull(spans);
        List<ScratchEditorImage> images = [];
        if (spans.Count == 0)
        {
            AddImages(images, 0, index.Count);
            return images;
        }

        foreach (EditSelection span in spans)
        {
            AddImages(images, index.CountBefore(span.Start), index.CountBefore(span.End));
        }

        return images;
    }

    /// <summary>The image inside the selection when it holds exactly one.</summary>
    public bool TryGetOnly(EditSelection selection, [NotNullWhen(true)] out ScratchEditorImage image)
    {
        image = default!;
        List<ScratchEditorImage> found = [];
        AddImages(found, index.CountBefore(selection.Start), index.CountBefore(selection.End));
        if (found.Count != 1)
        {
            return false;
        }

        image = found[0];
        return true;
    }

    /// <summary>The images the changes removed for good, which excludes the ones they put back in another place.</summary>
    public static IReadOnlyList<CanvasEditorImageEntry> FindRemoved(IReadOnlyList<EditChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        List<CanvasEditorImageEntry> removed = [];
        foreach (EditChange change in changes)
        {
            removed.AddRange(change.RemovedAttachments.Select(attachment => attachment.Payload).OfType<CanvasEditorImageEntry>());
        }

        if (removed.Count == 0)
        {
            return removed;
        }

        HashSet<IEditPayload> kept = new(ReferenceEqualityComparer.Instance);
        foreach (EditChange change in changes)
        {
            kept.UnionWith(change.InsertedAttachments.Select(attachment => attachment.Payload));
        }

        removed.RemoveAll(kept.Contains);
        return removed;
    }

    private void AddImages(List<ScratchEditorImage> images, int firstOrdinal, int endOrdinal)
    {
        for (int ordinal = firstOrdinal; ordinal < endOrdinal; ordinal++)
        {
            if (GetEntry(ordinal) is { } entry)
            {
                images.Add(entry.ToImage(index.GetPosition(ordinal)));
            }
        }
    }
}
