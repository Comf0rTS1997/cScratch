namespace cScratch.Core.Editing;

/// <summary>A replacement of a document range by typed or composed text; the caret ends after the text.</summary>
public readonly record struct EditInputEdit(int Start, int Length, string Text)
{
    public int CaretAfter => Start + Text.Length;

    /// <summary>The same edit with its range moved inside a text of the given length, for a range that went stale.</summary>
    public EditInputEdit ClampTo(int textLength)
    {
        int start = Math.Clamp(Start, 0, textLength);
        int length = Math.Clamp(Length, 0, textLength - start);
        return new EditInputEdit(start, length, Text);
    }
}
