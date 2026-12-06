namespace cScratch.Core.Editing;

/// <summary>The changes a drop makes to the text and the selection afterwards, ready to be applied as one undo step.</summary>
public sealed class EditDropPlan
{
    private static readonly EditDropPlan Nothing = new([], EditSelection.Caret(0));

    private EditDropPlan(IReadOnlyList<EditChange> changes, EditSelection selectionAfter)
    {
        Changes = changes;
        SelectionAfter = selectionAfter;
    }

    /// <summary>Ascending and not overlapping, with offsets in the text before the drop.</summary>
    public IReadOnlyList<EditChange> Changes { get; }

    /// <summary>The dropped text, in the coordinates of the text after the drop.</summary>
    public EditSelection SelectionAfter { get; }

    public bool IsEmpty => Changes.Count == 0;

    /// <summary>Plans a drop at the position; a move inside the editor keeps its object markers, any other drop inserts plain text.</summary>
    public static EditDropPlan Create(int textLength, EditDropSource source, int position, EditDropEffect effect)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(textLength);
        int at = Math.Clamp(position, 0, textLength);
        if (effect == EditDropEffect.None || source.Text.Length == 0 || source.IsOverOrigin(at))
        {
            return Nothing;
        }

        return effect.HasFlag(EditDropEffect.Move) && source.Origin is { } origin
            ? CreateMove(source, origin, at)
            : CreateInsertion(source, at);
    }

    /// <summary>Plans the removal of the dragged text after another app took it with a move.</summary>
    public static EditDropPlan CreateRemoval(EditDropSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Origin is not { } origin || origin.Length == 0)
        {
            return Nothing;
        }

        return new EditDropPlan([new EditChange(origin.Start, source.Text, string.Empty)], EditSelection.Caret(origin.Start));
    }

    private static EditDropPlan CreateInsertion(EditDropSource source, int at)
    {
        string plain = source.PlainText;
        if (plain.Length == 0)
        {
            return Nothing;
        }

        return new EditDropPlan([new EditChange(at, string.Empty, plain)], new EditSelection(at, plain.Length));
    }

    private static EditDropPlan CreateMove(EditDropSource source, EditSelection origin, int at)
    {
        EditChange removal = new(origin.Start, source.Text, string.Empty);
        EditChange insertion = new(at, string.Empty, source.Text, [], source.Attachments);
        bool isForward = at > origin.End;
        EditChange[] changes = isForward ? [removal, insertion] : [insertion, removal];
        return new EditDropPlan(changes, new EditSelection(isForward ? at - origin.Length : at, origin.Length));
    }
}
