using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>Splits the selection holding a position into two marks; the text and the undo history stay untouched.</summary>
public sealed partial class CanvasEditor
{
    /// <summary>True when the position lies strictly inside one of the selections, which the context menu offers to split there.</summary>
    private bool CanSplitAt(int position)
    {
        return SelectionCount > 0 && PlanMarkSplit(position) is not null;
    }

    /// <summary>Replaces the selection holding the position with two marks; the live selection collapses to a caret at the split when it was split or duplicates the split mark.</summary>
    private bool TrySplitSelectionAt(int position)
    {
        // The selections can have changed since the menu opened, which leaves nothing to split there.
        if (PlanMarkSplit(position) is not { } plan)
        {
            return false;
        }

        if (plan.CollapsesCurrent)
        {
            // Collapsing first keeps the live selection's text from counting as an extra selection.
            SetCaret(EditCaret.At(plan.Index), false);
        }

        markSet.ApplySplit(plan);
        OnMarksChanged();
        return true;
    }

    private bool TrySplitAndCompareAt(int position)
    {
        if (!TrySplitSelectionAt(position))
        {
            return false;
        }

        RaiseCompareRequested();
        return true;
    }

    private EditSelectionSplitPlan? PlanMarkSplit(int position)
    {
        return markSet.PlanSplit(Selection, document.GetText(), position);
    }
}
