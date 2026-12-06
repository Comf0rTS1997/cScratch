namespace cScratch.Core.Editing;

/// <summary>Half-open character range [Start, End) of the document as a screen reader holds it; an empty range is a position between two characters.</summary>
public readonly record struct EditAutomationRange(int Start, int End)
{
    public int Length => End - Start;

    public bool IsEmpty => Start == End;

    public static EditAutomationRange At(int position)
    {
        return new EditAutomationRange(position, position);
    }

    public static EditAutomationRange FromSelection(EditSelection selection)
    {
        return new EditAutomationRange(selection.Start, selection.End);
    }

    public EditSelection ToSelection()
    {
        return new EditSelection(Start, Length);
    }

    /// <summary>The range with both ends inside the text, which keeps a range held across edits usable.</summary>
    public EditAutomationRange Clamp(int textLength)
    {
        int start = Math.Clamp(Start, 0, textLength);
        return new EditAutomationRange(start, Math.Clamp(End, start, textLength));
    }

    public int GetEndpoint(EditAutomationEndpoint endpoint)
    {
        return endpoint == EditAutomationEndpoint.Start ? Start : End;
    }

    /// <summary>Moves one end and drags the other along when they would cross.</summary>
    public EditAutomationRange WithEndpoint(EditAutomationEndpoint endpoint, int position)
    {
        if (endpoint == EditAutomationEndpoint.Start)
        {
            return new EditAutomationRange(position, Math.Max(End, position));
        }

        return new EditAutomationRange(Math.Min(Start, position), position);
    }

    /// <summary>Compares an end of this range with an end of another; negative when it lies before, zero when equal.</summary>
    public int CompareEndpoint(EditAutomationEndpoint endpoint, EditAutomationRange other, EditAutomationEndpoint otherEndpoint)
    {
        return GetEndpoint(endpoint).CompareTo(other.GetEndpoint(otherEndpoint));
    }

    /// <summary>The part both ranges cover, where an empty range inside the other counts as shared.</summary>
    public bool TryIntersect(EditAutomationRange other, out EditAutomationRange common)
    {
        int start = Math.Max(Start, other.Start);
        int end = Math.Min(End, other.End);
        common = new EditAutomationRange(start, Math.Max(start, end));
        return IsEmpty || other.IsEmpty ? start <= end : start < end;
    }
}
