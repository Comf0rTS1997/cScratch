namespace cScratch.Core.Editing;

/// <summary>The caret and the selection anchor; IsUpstream shows a caret at the end of a wrapped row on that row instead of the start of the next.</summary>
public readonly record struct EditCaret(int Anchor, int Position, bool IsUpstream)
{
    public bool IsEmpty => Anchor == Position;

    public EditSelection Selection => new(Math.Min(Anchor, Position), Math.Abs(Position - Anchor));

    public static EditCaret At(int position)
    {
        return new EditCaret(position, position, false);
    }

    /// <summary>The anchor is the start of the selection and the caret its end, like a selection made by code.</summary>
    public static EditCaret FromSelection(EditSelection selection)
    {
        return new EditCaret(selection.Start, selection.End, false);
    }

    /// <summary>Moves the caret and takes the anchor along unless the selection is being extended.</summary>
    public EditCaret MoveTo(int position, bool extend, bool isUpstream)
    {
        return new EditCaret(extend ? Anchor : position, position, isUpstream);
    }

    public EditCaret ClampTo(int textLength)
    {
        return new EditCaret(Math.Clamp(Anchor, 0, textLength), Math.Clamp(Position, 0, textLength), IsUpstream);
    }
}
