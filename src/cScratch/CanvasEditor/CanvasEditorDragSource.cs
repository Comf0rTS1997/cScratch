using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>Reads the dragged range out of the document together with the images inside it, so a move keeps them.</summary>
internal static class CanvasEditorDragSource
{
    public static EditDropSource Capture(EditDocument document, CanvasEditorImageCatalog images, EditSelection range)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(images);
        string text = document.GetText(range.Start, range.Length);
        return new EditDropSource(text, CaptureAttachments(images, range), range);
    }

    private static IReadOnlyList<EditAttachment> CaptureAttachments(CanvasEditorImageCatalog images, EditSelection range)
    {
        if (images.IsEmpty)
        {
            return Array.Empty<EditAttachment>();
        }

        List<EditAttachment> attachments = new();
        int end = images.CountBefore(range.End);
        for (int ordinal = images.CountBefore(range.Start); ordinal < end; ordinal++)
        {
            if (images.GetEntry(ordinal) is { } entry)
            {
                attachments.Add(new EditAttachment(images.GetPosition(ordinal) - range.Start, entry));
            }
        }

        return attachments;
    }
}
