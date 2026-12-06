namespace cScratch.Core.Editing;

/// <summary>Decides whether a selection can be split at a text index and what the two halves are.</summary>
public static class EditSelectionSplit
{
    /// <summary>Plans a split of the selection the snapped index lies strictly inside, or null when there is none; the live selection wins over marks.</summary>
    public static EditSelectionSplitPlan? Plan(
        IReadOnlyList<EditSelectionSplitMark> marks,
        EditSelection current,
        int nextColorIndex,
        int colorCount,
        string text,
        int index)
    {
        ArgumentNullException.ThrowIfNull(marks);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(colorCount);
        ArgumentOutOfRangeException.ThrowIfNegative(nextColorIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(nextColorIndex, colorCount);
        int boundary = EditSelectionSplitBoundary.Snap(text, index);
        if (IsStrictlyInside(current, boundary))
        {
            return PlanForCurrent(marks, current, boundary, nextColorIndex, colorCount);
        }

        int markIndex = FindContaining(marks, boundary);
        return markIndex < 0 ? null : PlanForMark(marks[markIndex], markIndex, false, boundary, nextColorIndex);
    }

    /// <summary>List position of the last mark with start &lt; index &lt; end, since later marks are painted over earlier ones; -1 when there is none.</summary>
    public static int FindContaining(IReadOnlyList<EditSelectionSplitMark> marks, int index)
    {
        ArgumentNullException.ThrowIfNull(marks);
        for (int position = marks.Count - 1; position >= 0; position--)
        {
            if (IsStrictlyInside(marks[position].Span, index))
            {
                return position;
            }
        }

        return -1;
    }

    private static bool IsStrictlyInside(EditSelection selection, int index)
    {
        return index > selection.Start && index < selection.End;
    }

    // A mark with exactly the live selection's range is the live selection kept by Ctrl+D, so splitting both would leave three selections.
    private static EditSelectionSplitPlan PlanForCurrent(IReadOnlyList<EditSelectionSplitMark> marks, EditSelection current, int boundary, int nextColorIndex, int colorCount)
    {
        int duplicate = FindWithSpan(marks, current);
        if (duplicate >= 0)
        {
            return PlanForMark(marks[duplicate], duplicate, true, boundary, nextColorIndex);
        }

        return CreatePlan(marks.Count, true, true, current, boundary, nextColorIndex, (nextColorIndex + 1) % colorCount);
    }

    private static EditSelectionSplitPlan PlanForMark(EditSelectionSplitMark mark, int markIndex, bool collapsesCurrent, int boundary, int nextColorIndex)
    {
        return CreatePlan(markIndex, false, collapsesCurrent, mark.Span, boundary, mark.ColorIndex, nextColorIndex);
    }

    private static int FindWithSpan(IReadOnlyList<EditSelectionSplitMark> marks, EditSelection span)
    {
        for (int position = marks.Count - 1; position >= 0; position--)
        {
            if (marks[position].Span == span)
            {
                return position;
            }
        }

        return -1;
    }

    private static EditSelectionSplitPlan CreatePlan(int markIndex, bool splitsCurrent, bool collapsesCurrent, EditSelection span, int boundary, int firstColorIndex, int secondColorIndex)
    {
        return new EditSelectionSplitPlan(
            markIndex,
            splitsCurrent,
            collapsesCurrent,
            new EditSelectionSplitMark(new EditSelection(span.Start, boundary - span.Start), firstColorIndex),
            new EditSelectionSplitMark(new EditSelection(boundary, span.End - boundary), secondColorIndex));
    }
}
