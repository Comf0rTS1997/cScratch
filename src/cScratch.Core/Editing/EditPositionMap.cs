namespace cScratch.Core.Editing;

/// <summary>Moves a text position through a change set so marks and highlights keep pointing at the same text.</summary>
public static class EditPositionMap
{
    /// <summary>Position after the changes; a position at an insertion or inside replaced text stays before or moves after the new text, as the bias says.</summary>
    public static int Map(int position, IReadOnlyList<EditChange> changes, EditPositionBias bias)
    {
        ArgumentNullException.ThrowIfNull(changes);
        int shift = 0;
        foreach (EditChange change in changes)
        {
            if (position < change.Offset || (position == change.Offset && change.RemovedText.Length == 0 && bias == EditPositionBias.Before))
            {
                break;
            }

            if (position >= change.RemovedEnd)
            {
                shift += change.Delta;
                continue;
            }

            return change.Offset + shift + (bias == EditPositionBias.After ? change.InsertedText.Length : 0);
        }

        return position + shift;
    }

    /// <summary>Maps both ends of a span: the start stays before text inserted at it and the end stays before text inserted at it, so a span never grows from the outside.</summary>
    public static EditSelection MapSpan(EditSelection span, IReadOnlyList<EditChange> changes)
    {
        int start = Map(span.Start, changes, EditPositionBias.After);
        int end = Math.Max(start, Map(span.End, changes, EditPositionBias.Before));
        return new EditSelection(start, end - start);
    }
}
