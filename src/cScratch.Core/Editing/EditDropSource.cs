namespace cScratch.Core.Editing;

/// <summary>The text of a drag with the range it came from in the document; the origin is null for text dragged in from elsewhere.</summary>
public sealed class EditDropSource
{
    private const string OriginLengthMessage = "The origin of a drop source must be exactly as long as its text.";

    public EditDropSource(string text, IReadOnlyList<EditAttachment> attachments, EditSelection? origin)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(attachments);
        if (origin is { } range && range.Length != text.Length)
        {
            throw new ArgumentException(OriginLengthMessage, nameof(origin));
        }

        Text = text;
        Attachments = attachments;
        Origin = origin;
    }

    /// <summary>The text exactly as it is in the document, object markers included.</summary>
    public string Text { get; }

    /// <summary>The payloads of the object markers of the text, by index in the text.</summary>
    public IReadOnlyList<EditAttachment> Attachments { get; }

    public EditSelection? Origin { get; }

    /// <summary>The text without object markers and with '\n' line breaks, which is what a copy inserts.</summary>
    public string PlainText => EditObjectMarker.Strip(EditLineBreaks.Normalize(Text));

    public static EditDropSource FromOutside(string text)
    {
        return new EditDropSource(text, [], null);
    }

    /// <summary>True when the position lies in the origin, edges included, where a drop is not wanted.</summary>
    public bool IsOverOrigin(int position)
    {
        return Origin is { } range && position >= range.Start && position <= range.End;
    }

    /// <summary>True when the document still holds exactly the dragged text at the origin.</summary>
    public bool IsIntactIn(EditDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return Origin is { } range
            && range.End <= document.Length
            && string.Equals(document.GetText(range.Start, range.Length), Text, StringComparison.Ordinal);
    }
}
