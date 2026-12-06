namespace cScratch.Core.Editing;

/// <summary>The kept selections in creation order, each with its colour index; they follow the text through edits and drop out once their whole text is gone.</summary>
public sealed class EditMarkSet
{
    private const string MismatchedPlanMessage = "The split plan does not belong to these marks.";

    private readonly List<EditSelectionSplitMark> marks = [];
    private readonly int colorCount;
    private int nextColorIndex;

    public EditMarkSet(int colorCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(colorCount);
        this.colorCount = colorCount;
    }

    /// <summary>Marks that still have text, in creation order.</summary>
    public IReadOnlyList<EditSelectionSplitMark> Marks => marks;

    public int Count => marks.Count;

    /// <summary>Colour index the next mark, and meanwhile the current selection, uses.</summary>
    public int NextColorIndex => nextColorIndex;

    /// <summary>Adds the span unless it is empty or already marked.</summary>
    public bool TryAdd(EditSelection span)
    {
        if (span.IsEmpty || IsMarked(span))
        {
            return false;
        }

        marks.Add(new EditSelectionSplitMark(span, nextColorIndex));
        AdvanceColor(1);
        return true;
    }

    /// <summary>Forgets every mark and starts the colours over; true when there were marks.</summary>
    public bool Clear()
    {
        bool hadMarks = marks.Count > 0;
        marks.Clear();
        nextColorIndex = 0;
        return hadMarks;
    }

    /// <summary>Moves the marks through changes in old-text coordinates; true when edits removed marks, whose colours are not handed out again.</summary>
    public bool MapThrough(IReadOnlyList<EditChange> changes)
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (marks.Count == 0 || changes.Count == 0)
        {
            return false;
        }

        int kept = 0;
        for (int index = 0; index < marks.Count; index++)
        {
            EditSelection mapped = EditPositionMap.MapSpan(marks[index].Span, changes);
            if (!mapped.IsEmpty)
            {
                marks[kept] = marks[index] with { Span = mapped };
                kept++;
            }
        }

        int removed = marks.Count - kept;
        marks.RemoveRange(kept, removed);
        return removed > 0;
    }

    /// <summary>Plans a split of the selection the position lies strictly inside, or null when there is none; the current selection wins over marks.</summary>
    public EditSelectionSplitPlan? PlanSplit(EditSelection current, string text, int position)
    {
        return EditSelectionSplit.Plan(marks, current, nextColorIndex, colorCount, text, position);
    }

    /// <summary>Puts the halves where the split mark was, or after the last mark when the current selection was split.</summary>
    public void ApplySplit(EditSelectionSplitPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        EnsurePlanFits(plan);
        if (!plan.SplitsCurrent)
        {
            marks.RemoveAt(plan.MarkIndex);
        }

        marks.Insert(plan.MarkIndex, plan.First);
        marks.Insert(plan.MarkIndex + 1, plan.Second);
        AdvanceColor(plan.ColorsConsumed);
    }

    private bool IsMarked(EditSelection span)
    {
        foreach (EditSelectionSplitMark mark in marks)
        {
            if (mark.Span == span)
            {
                return true;
            }
        }

        return false;
    }

    private void AdvanceColor(int steps)
    {
        nextColorIndex = (nextColorIndex + steps) % colorCount;
    }

    private void EnsurePlanFits(EditSelectionSplitPlan plan)
    {
        int lastIndex = plan.SplitsCurrent ? marks.Count : marks.Count - 1;
        if (plan.MarkIndex < 0 || plan.MarkIndex > lastIndex)
        {
            throw new ArgumentException(MismatchedPlanMessage, nameof(plan));
        }
    }
}
