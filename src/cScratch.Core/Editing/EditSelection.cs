namespace cScratch.Core.Editing;

/// <summary>Selection in editor text coordinates; an empty selection is a caret.</summary>
public readonly record struct EditSelection(int Start, int Length)
{
    public int End => Start + Length;

    public bool IsEmpty => Length == 0;

    public static EditSelection Caret(int position)
    {
        return new EditSelection(position, 0);
    }

    public EditSelection ClampTo(int textLength)
    {
        int start = Math.Clamp(Start, 0, textLength);
        int end = Math.Clamp(End, start, textLength);
        return new EditSelection(start, end - start);
    }
}
