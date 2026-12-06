namespace cScratch.Core.Editing;

/// <summary>Reads and searches the text of a range without copying more of the document than the answer needs.</summary>
public static class EditAutomationText
{
    /// <summary>The value of maxLength that asks for the whole range.</summary>
    public const int NoLimit = -1;

    /// <summary>Characters searched per read, so a search over a large range never holds the whole range as one string.</summary>
    private const int SearchChunkLength = 1 << 16;

    /// <summary>The text of the range, cut to maxLength characters without splitting a surrogate pair.</summary>
    public static string Read(EditDocument document, EditAutomationRange range, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, NoLimit);
        EditAutomationRange clamped = range.Clamp(document.Length);
        int length = maxLength == NoLimit ? clamped.Length : Math.Min(clamped.Length, maxLength);
        bool isCut = length < clamped.Length;
        if (isCut && length > 0 && char.IsHighSurrogate(document.CharAt(clamped.Start + length - 1)))
        {
            length--;
        }

        return length == 0 ? string.Empty : document.GetText(clamped.Start, length);
    }

    /// <summary>The first match of the text inside the range, or the last when searching backward; null when there is none.</summary>
    public static EditAutomationRange? Find(EditDocument document, EditAutomationRange range, string text, bool isBackward, bool ignoreCase)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrEmpty(text);
        EditAutomationRange clamped = range.Clamp(document.Length);
        if (clamped.Length < text.Length)
        {
            return null;
        }

        StringComparison comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        int found = isBackward ? FindBackward(document, clamped, text, comparison) : FindForward(document, clamped, text, comparison);
        return found < 0 ? null : new EditAutomationRange(found, found + text.Length);
    }

    // Each chunk reaches text.Length - 1 characters into the next one, so a match across the seam is still seen.
    private static int FindForward(EditDocument document, EditAutomationRange range, string text, StringComparison comparison)
    {
        for (int chunkStart = range.Start; chunkStart + text.Length <= range.End; chunkStart += SearchChunkLength)
        {
            int length = Math.Min(SearchChunkLength + text.Length - 1, range.End - chunkStart);
            int index = document.GetText(chunkStart, length).AsSpan().IndexOf(text, comparison);
            if (index >= 0)
            {
                return chunkStart + index;
            }
        }

        return -1;
    }

    private static int FindBackward(EditDocument document, EditAutomationRange range, string text, StringComparison comparison)
    {
        for (int chunkEnd = range.End; chunkEnd - text.Length >= range.Start; chunkEnd -= SearchChunkLength)
        {
            int chunkStart = Math.Max(range.Start, chunkEnd - SearchChunkLength - text.Length + 1);
            int index = document.GetText(chunkStart, chunkEnd - chunkStart).AsSpan().LastIndexOf(text, comparison);
            if (index >= 0)
            {
                return chunkStart + index;
            }
        }

        return -1;
    }
}
