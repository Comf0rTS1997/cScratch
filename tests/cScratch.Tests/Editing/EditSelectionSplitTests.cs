using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditSelectionSplitTests
{
    private const int ColorCount = 6;
    private const string Text = "0123456789012345678901234567890123456789";
    private const string Grinning = "\U0001F600";
    private static readonly EditSelection noSelection = EditSelection.Caret(0);

    private static EditSelectionSplitMark Mark(int start, int length, int colorIndex)
    {
        return new EditSelectionSplitMark(new EditSelection(start, length), colorIndex);
    }

    private static EditSelectionSplitPlan? PlanSplit(EditSelectionSplitMark[] marks, EditSelection current, int nextColorIndex, string text, int index)
    {
        return EditSelectionSplit.Plan(marks, current, nextColorIndex, ColorCount, text, index);
    }

    [Fact]
    public void Plan_CurrentSelection_SplitsIntoTwoHalvesWithTheNextTwoColors()
    {
        EditSelectionSplitPlan? plan = PlanSplit([], new EditSelection(2, 8), 2, Text, 6);

        Assert.NotNull(plan);
        Assert.True(plan.SplitsCurrent);
        Assert.True(plan.CollapsesCurrent);
        Assert.Equal(0, plan.MarkIndex);
        Assert.Equal(Mark(2, 4, 2), plan.First);
        Assert.Equal(Mark(6, 4, 3), plan.Second);
        Assert.Equal(6, plan.Index);
        Assert.Equal(2, plan.ColorsConsumed);
    }

    [Fact]
    public void Plan_CurrentSelection_SecondColorWrapsAroundThePalette()
    {
        EditSelectionSplitPlan? plan = PlanSplit([], new EditSelection(0, 10), ColorCount - 1, Text, 5);

        Assert.NotNull(plan);
        Assert.Equal(ColorCount - 1, plan.First.ColorIndex);
        Assert.Equal(0, plan.Second.ColorIndex);
    }

    [Fact]
    public void Plan_CurrentSelection_LandsAfterTheExistingMarks()
    {
        EditSelectionSplitMark[] marks = [Mark(30, 5, 0), Mark(20, 5, 1)];

        EditSelectionSplitPlan? plan = PlanSplit(marks, new EditSelection(0, 10), 2, Text, 5);

        Assert.NotNull(plan);
        Assert.True(plan.SplitsCurrent);
        Assert.Equal(2, plan.MarkIndex);
    }

    [Fact]
    public void Plan_Mark_FirstHalfKeepsItsColorAndSecondTakesTheNextOne()
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(4, 12, 1)], noSelection, 2, Text, 10);

        Assert.NotNull(plan);
        Assert.False(plan.SplitsCurrent);
        Assert.False(plan.CollapsesCurrent);
        Assert.Equal(0, plan.MarkIndex);
        Assert.Equal(Mark(4, 6, 1), plan.First);
        Assert.Equal(Mark(10, 6, 2), plan.Second);
        Assert.Equal(1, plan.ColorsConsumed);
    }

    [Fact]
    public void Plan_Mark_SecondColorWrapsAroundThePalette()
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(0, 10, 3)], noSelection, ColorCount - 1, Text, 5);

        Assert.NotNull(plan);
        Assert.Equal(3, plan.First.ColorIndex);
        Assert.Equal(ColorCount - 1, plan.Second.ColorIndex);
    }

    [Fact]
    public void Plan_SeveralMarks_SplitsOnlyTheOneUnderTheIndex()
    {
        EditSelectionSplitMark[] marks = [Mark(0, 5, 0), Mark(10, 10, 1), Mark(30, 5, 2)];

        EditSelectionSplitPlan? plan = PlanSplit(marks, noSelection, 3, Text, 15);

        Assert.NotNull(plan);
        Assert.Equal(1, plan.MarkIndex);
        Assert.Equal(Mark(10, 5, 1), plan.First);
        Assert.Equal(Mark(15, 5, 3), plan.Second);
    }

    [Fact]
    public void Plan_MarksOutOfDocumentOrder_ReportsThePositionInTheList()
    {
        EditSelectionSplitMark[] marks = [Mark(30, 5, 0), Mark(0, 5, 1), Mark(10, 10, 2)];

        EditSelectionSplitPlan? plan = PlanSplit(marks, noSelection, 3, Text, 12);

        Assert.NotNull(plan);
        Assert.Equal(2, plan.MarkIndex);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(5)]
    [InlineData(25)]
    [InlineData(0)]
    [InlineData(40)]
    public void Plan_IndexAtOrOutsideTheEdges_IsNotOffered(int index)
    {
        Assert.Null(PlanSplit([Mark(10, 10, 0)], noSelection, 1, Text, index));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(5)]
    [InlineData(25)]
    public void Plan_CurrentSelectionIndexAtOrOutsideTheEdges_IsNotOffered(int index)
    {
        Assert.Null(PlanSplit([], new EditSelection(10, 10), 1, Text, index));
    }

    [Theory]
    [InlineData(11)]
    [InlineData(19)]
    public void Plan_IndexNextToAnEdge_IsOffered(int index)
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(10, 10, 0)], noSelection, 1, Text, index);

        Assert.NotNull(plan);
        Assert.Equal(index, plan.Index);
    }

    [Fact]
    public void Plan_NothingSelected_IsNotOffered()
    {
        Assert.Null(PlanSplit([], EditSelection.Caret(7), 0, Text, 7));
    }

    [Fact]
    public void Plan_EmptyMark_IsNotOffered()
    {
        Assert.Null(PlanSplit([Mark(8, 0, 0)], noSelection, 1, Text, 8));
    }

    [Fact]
    public void Plan_IndexInsideSurrogatePair_SnapsToThePairEnd()
    {
        string text = "ab" + Grinning + "cd";

        EditSelectionSplitPlan? plan = PlanSplit([], new EditSelection(0, text.Length), 0, text, 3);

        Assert.NotNull(plan);
        Assert.Equal(4, plan.Index);
        Assert.Equal(new EditSelection(0, 4), plan.First.Span);
        Assert.Equal(new EditSelection(4, 2), plan.Second.Span);
    }

    [Fact]
    public void Plan_IndexInsideCombiningSequence_SnapsToTheSequenceEnd()
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(0, 4, 0)], noSelection, 1, "xe\u0301y", 2);

        Assert.NotNull(plan);
        Assert.Equal(3, plan.Index);
    }

    [Fact]
    public void Plan_SnapReachingTheSelectionEdge_IsNotOffered()
    {
        string text = "ab" + Grinning + "cd";

        Assert.Null(PlanSplit([Mark(2, 2, 0)], noSelection, 1, text, 3));
    }

    [Fact]
    public void Plan_CurrentSelectionAndMarkBothContainTheIndex_SplitsTheCurrentSelection()
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(0, 20, 0)], new EditSelection(4, 10), 1, Text, 8);

        Assert.NotNull(plan);
        Assert.True(plan.SplitsCurrent);
        Assert.Equal(new EditSelection(4, 4), plan.First.Span);
    }

    [Fact]
    public void Plan_CurrentSelectionEqualToAMark_SplitsTheMarkAndCollapsesTheCurrentSelection()
    {
        EditSelectionSplitMark[] marks = [Mark(0, 5, 0), Mark(10, 10, 1), Mark(30, 5, 2)];

        EditSelectionSplitPlan? plan = PlanSplit(marks, new EditSelection(10, 10), 3, Text, 15);

        Assert.NotNull(plan);
        Assert.False(plan.SplitsCurrent);
        Assert.True(plan.CollapsesCurrent);
        Assert.Equal(1, plan.MarkIndex);
        Assert.Equal(Mark(10, 5, 1), plan.First);
        Assert.Equal(Mark(15, 5, 3), plan.Second);
        Assert.Equal(1, plan.ColorsConsumed);
    }

    [Fact]
    public void Plan_CurrentSelectionEqualToSeveralMarks_SplitsTheLatestOne()
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(10, 10, 0), Mark(10, 10, 1)], new EditSelection(10, 10), 2, Text, 15);

        Assert.NotNull(plan);
        Assert.False(plan.SplitsCurrent);
        Assert.Equal(1, plan.MarkIndex);
        Assert.Equal(1, plan.First.ColorIndex);
    }

    [Theory]
    [InlineData(10, 8)]
    [InlineData(9, 10)]
    [InlineData(10, 11)]
    public void Plan_CurrentSelectionOverlappingAMarkWithoutMatchingIt_StillSplitsTheCurrentSelection(int start, int length)
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(10, 10, 0)], new EditSelection(start, length), 1, Text, 15);

        Assert.NotNull(plan);
        Assert.True(plan.SplitsCurrent);
        Assert.True(plan.CollapsesCurrent);
        Assert.Equal(1, plan.MarkIndex);
        Assert.Equal(new EditSelection(start, 15 - start), plan.First.Span);
    }

    [Fact]
    public void Plan_MarkSplitWhileTheCurrentSelectionIsElsewhere_LeavesTheCurrentSelectionAlone()
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(10, 10, 0)], new EditSelection(30, 5), 1, Text, 15);

        Assert.NotNull(plan);
        Assert.False(plan.CollapsesCurrent);
    }

    [Fact]
    public void Plan_OverlappingMarks_SplitsTheLatestOne()
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(0, 20, 0), Mark(5, 10, 1)], noSelection, 2, Text, 8);

        Assert.NotNull(plan);
        Assert.Equal(1, plan.MarkIndex);
    }

    [Fact]
    public void Plan_HalvesTogetherCoverTheSplitSelectionExactly()
    {
        EditSelectionSplitPlan? plan = PlanSplit([Mark(7, 13, 4)], noSelection, 5, Text, 11);

        Assert.NotNull(plan);
        Assert.Equal(7, plan.First.Span.Start);
        Assert.Equal(plan.First.Span.End, plan.Second.Span.Start);
        Assert.Equal(20, plan.Second.Span.End);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(ColorCount, -1)]
    [InlineData(ColorCount, ColorCount)]
    [InlineData(1, 1)]
    public void Plan_InvalidColors_Throw(int colorCount, int nextColorIndex)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EditSelectionSplit.Plan([], EditSelection.Caret(0), nextColorIndex, colorCount, Text, 5));
    }

    [Fact]
    public void FindContaining_ReturnsMinusOneWhenNoMarkContainsTheIndex()
    {
        Assert.Equal(-1, EditSelectionSplit.FindContaining([Mark(0, 5, 0), Mark(10, 5, 1)], 7));
    }

    [Fact]
    public void FindContaining_IgnoresTheEdgesOfAMark()
    {
        EditSelectionSplitMark[] marks = [Mark(10, 5, 0)];

        Assert.Equal(-1, EditSelectionSplit.FindContaining(marks, 10));
        Assert.Equal(-1, EditSelectionSplit.FindContaining(marks, 15));
        Assert.Equal(0, EditSelectionSplit.FindContaining(marks, 11));
        Assert.Equal(0, EditSelectionSplit.FindContaining(marks, 14));
    }

    [Fact]
    public void FindContaining_PrefersTheLatestOfOverlappingMarks()
    {
        Assert.Equal(2, EditSelectionSplit.FindContaining([Mark(0, 20, 0), Mark(30, 5, 1), Mark(5, 10, 2)], 8));
    }

    [Fact]
    public void FindContaining_NoMarks_ReturnsMinusOne()
    {
        Assert.Equal(-1, EditSelectionSplit.FindContaining([], 3));
    }
}
