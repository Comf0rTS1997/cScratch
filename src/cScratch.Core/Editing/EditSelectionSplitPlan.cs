namespace cScratch.Core.Editing;

/// <summary>Where a split lands and the two coloured halves it leaves; MarkIndex is the split mark's list position, or the mark count when the live selection was split; CollapsesCurrent says the live selection must become a caret.</summary>
public sealed record EditSelectionSplitPlan(int MarkIndex, bool SplitsCurrent, bool CollapsesCurrent, EditSelectionSplitMark First, EditSelectionSplitMark Second)
{
    private const int ColorsConsumedBySplittingMark = 1;
    private const int ColorsConsumedBySplittingCurrent = 2;

    /// <summary>The caret boundary both halves meet at.</summary>
    public int Index => First.Span.End;

    /// <summary>How many mark colours the split uses up, so the next new mark does not repeat one of them.</summary>
    public int ColorsConsumed => SplitsCurrent ? ColorsConsumedBySplittingCurrent : ColorsConsumedBySplittingMark;
}
