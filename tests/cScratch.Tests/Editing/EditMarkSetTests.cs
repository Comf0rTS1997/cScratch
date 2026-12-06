using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditMarkSetTests
{
    private const int ColorCount = 6;
    private const string Text = "0123456789012345678901234567890123456789";

    private static EditMarkSet CreateSet()
    {
        return new EditMarkSet(ColorCount);
    }

    private static EditSelection Span(int start, int length)
    {
        return new EditSelection(start, length);
    }

    private static EditSelectionSplitMark Mark(int start, int length, int colorIndex)
    {
        return new EditSelectionSplitMark(Span(start, length), colorIndex);
    }

    private static EditChange Insert(int offset, string text)
    {
        return new EditChange(offset, string.Empty, text);
    }

    private static EditChange Delete(int offset, string removed)
    {
        return new EditChange(offset, removed, string.Empty);
    }

    [Fact]
    public void Constructor_NoColors_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EditMarkSet(0));
    }

    [Fact]
    public void TryAdd_NonEmptySpan_KeepsItWithTheNextColor()
    {
        EditMarkSet marks = CreateSet();

        Assert.True(marks.TryAdd(Span(3, 4)));

        Assert.Equal([Mark(3, 4, 0)], marks.Marks);
        Assert.Equal(1, marks.NextColorIndex);
    }

    [Fact]
    public void TryAdd_EmptySpan_AddsNothing()
    {
        EditMarkSet marks = CreateSet();

        Assert.False(marks.TryAdd(EditSelection.Caret(5)));

        Assert.Equal(0, marks.Count);
        Assert.Equal(0, marks.NextColorIndex);
    }

    [Fact]
    public void TryAdd_SpanAlreadyMarked_AddsNothingAndKeepsTheColor()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(3, 4));

        Assert.False(marks.TryAdd(Span(3, 4)));

        Assert.Equal(1, marks.Count);
        Assert.Equal(1, marks.NextColorIndex);
    }

    [Fact]
    public void TryAdd_OverlappingSpan_IsAddedAsAnotherMark()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(3, 4));

        Assert.True(marks.TryAdd(Span(4, 6)));

        Assert.Equal([Mark(3, 4, 0), Mark(4, 6, 1)], marks.Marks);
    }

    [Fact]
    public void TryAdd_MoreMarksThanColors_CyclesThroughTheColors()
    {
        EditMarkSet marks = CreateSet();

        for (int index = 0; index <= ColorCount; index++)
        {
            marks.TryAdd(Span(index * 2, 1));
        }

        Assert.Equal(ColorCount + 1, marks.Count);
        Assert.Equal(ColorCount - 1, marks.Marks[ColorCount - 1].ColorIndex);
        Assert.Equal(0, marks.Marks[ColorCount].ColorIndex);
        Assert.Equal(1, marks.NextColorIndex);
    }

    [Fact]
    public void Clear_WithMarks_ForgetsThemAndStartsTheColorsOver()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(0, 2));
        marks.TryAdd(Span(5, 2));

        Assert.True(marks.Clear());

        Assert.Equal(0, marks.Count);
        Assert.Equal(0, marks.NextColorIndex);
    }

    [Fact]
    public void Clear_WithoutMarks_ReportsNothingChanged()
    {
        Assert.False(CreateSet().Clear());
    }

    [Fact]
    public void Clear_AfterEditsRemovedEveryMark_StillStartsTheColorsOver()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(2, 3));
        marks.MapThrough([Delete(0, Text[..10])]);

        Assert.False(marks.Clear());

        Assert.Equal(0, marks.NextColorIndex);
    }

    [Fact]
    public void MapThrough_InsertionBeforeTheMark_ShiftsIt()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(5, 3));

        Assert.False(marks.MapThrough([Insert(2, "abc")]));

        Assert.Equal([Mark(8, 3, 0)], marks.Marks);
    }

    [Fact]
    public void MapThrough_InsertionInsideTheMark_GrowsIt()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(5, 3));

        marks.MapThrough([Insert(6, "ab")]);

        Assert.Equal([Mark(5, 5, 0)], marks.Marks);
    }

    [Fact]
    public void MapThrough_InsertionAtTheEdgesOfTheMark_NeverGrowsIt()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(5, 3));

        marks.MapThrough([Insert(5, "ab")]);
        marks.MapThrough([Insert(10, "cd")]);

        Assert.Equal([Mark(7, 3, 0)], marks.Marks);
    }

    [Fact]
    public void MapThrough_InsertionAfterTheMark_LeavesItAlone()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(5, 3));

        marks.MapThrough([Insert(20, "abc")]);

        Assert.Equal([Mark(5, 3, 0)], marks.Marks);
    }

    [Fact]
    public void MapThrough_DeletionOverPartOfTheMark_ShrinksIt()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(5, 5));

        Assert.False(marks.MapThrough([Delete(8, "890")]));

        Assert.Equal([Mark(5, 3, 0)], marks.Marks);
    }

    [Fact]
    public void MapThrough_DeletionOfTheWholeMark_RemovesItAndReportsIt()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(5, 3));

        Assert.True(marks.MapThrough([Delete(4, "45678")]));

        Assert.Equal(0, marks.Count);
    }

    [Fact]
    public void MapThrough_TextTypedOverTheMark_RemovesIt()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(5, 3));

        Assert.True(marks.MapThrough([new EditChange(5, "567", "x")]));

        Assert.Equal(0, marks.Count);
    }

    [Fact]
    public void MapThrough_RemovedMark_KeepsTheOrderAndColorsOfTheOthers()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(0, 2));
        marks.TryAdd(Span(10, 2));
        marks.TryAdd(Span(20, 2));

        Assert.True(marks.MapThrough([Delete(10, "01")]));

        Assert.Equal([Mark(0, 2, 0), Mark(18, 2, 2)], marks.Marks);
    }

    [Fact]
    public void MapThrough_RemovedMark_DoesNotHandItsColorOutAgain()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(0, 2));
        marks.TryAdd(Span(10, 2));
        marks.MapThrough([Delete(10, "01")]);

        marks.TryAdd(Span(20, 2));

        Assert.Equal(2, marks.Marks[1].ColorIndex);
    }

    [Fact]
    public void MapThrough_SeveralChanges_MapsEveryMarkThroughAllOfThem()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(10, 4));
        marks.TryAdd(Span(30, 4));

        marks.MapThrough([Insert(0, "ab"), Delete(12, "23"), Insert(31, "zzz")]);

        Assert.Equal([Mark(12, 2, 0), Mark(30, 7, 1)], marks.Marks);
    }

    [Fact]
    public void MapThrough_WithoutMarksOrChanges_ReportsNothing()
    {
        EditMarkSet empty = CreateSet();
        EditMarkSet marked = CreateSet();
        marked.TryAdd(Span(1, 2));

        Assert.False(empty.MapThrough([Insert(0, "a")]));
        Assert.False(marked.MapThrough([]));
        Assert.Equal([Mark(1, 2, 0)], marked.Marks);
    }

    [Fact]
    public void PlanSplit_PositionInsideAMark_PlansTheMarkWithTheNextColor()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(10, 10));

        EditSelectionSplitPlan? plan = marks.PlanSplit(EditSelection.Caret(0), Text, 15);

        Assert.NotNull(plan);
        Assert.False(plan.SplitsCurrent);
        Assert.Equal(Mark(10, 5, 0), plan.First);
        Assert.Equal(Mark(15, 5, 1), plan.Second);
    }

    [Fact]
    public void PlanSplit_PositionOutsideEverySelection_PlansNothing()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(10, 10));

        Assert.Null(marks.PlanSplit(EditSelection.Caret(0), Text, 25));
        Assert.Null(marks.PlanSplit(EditSelection.Caret(0), Text, 10));
    }

    [Fact]
    public void ApplySplit_Mark_ReplacesItInPlaceAndUsesOneColor()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(0, 4));
        marks.TryAdd(Span(10, 10));
        marks.TryAdd(Span(30, 4));
        EditSelectionSplitPlan plan = marks.PlanSplit(EditSelection.Caret(0), Text, 15)!;

        marks.ApplySplit(plan);

        Assert.Equal([Mark(0, 4, 0), Mark(10, 5, 1), Mark(15, 5, 3), Mark(30, 4, 2)], marks.Marks);
        Assert.Equal(4, marks.NextColorIndex);
    }

    [Fact]
    public void ApplySplit_CurrentSelection_AppendsTheHalvesAndUsesTwoColors()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(30, 4));
        EditSelectionSplitPlan plan = marks.PlanSplit(Span(2, 8), Text, 6)!;

        marks.ApplySplit(plan);

        Assert.Equal([Mark(30, 4, 0), Mark(2, 4, 1), Mark(6, 4, 2)], marks.Marks);
        Assert.Equal(3, marks.NextColorIndex);
    }

    [Fact]
    public void ApplySplit_CurrentSelectionKeptAsMark_SplitsOnlyTheMark()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(2, 8));
        EditSelectionSplitPlan plan = marks.PlanSplit(Span(2, 8), Text, 6)!;

        marks.ApplySplit(plan);

        Assert.True(plan.CollapsesCurrent);
        Assert.Equal([Mark(2, 4, 0), Mark(6, 4, 1)], marks.Marks);
        Assert.Equal(2, marks.NextColorIndex);
    }

    [Fact]
    public void ApplySplit_ColorsWrapAroundThePalette()
    {
        EditMarkSet marks = CreateSet();
        for (int index = 0; index < ColorCount - 1; index++)
        {
            marks.TryAdd(Span(index * 6, 2));
        }

        marks.ApplySplit(marks.PlanSplit(Span(31, 8), Text, 35)!);

        Assert.Equal(ColorCount - 1, marks.Marks[ColorCount - 1].ColorIndex);
        Assert.Equal(0, marks.Marks[ColorCount].ColorIndex);
        Assert.Equal(1, marks.NextColorIndex);
    }

    [Fact]
    public void ApplySplit_PlanForOtherMarks_Throws()
    {
        EditMarkSet planned = CreateSet();
        planned.TryAdd(Span(10, 10));
        planned.TryAdd(Span(30, 4));
        EditSelectionSplitPlan plan = planned.PlanSplit(EditSelection.Caret(0), Text, 32)!;
        EditMarkSet other = CreateSet();
        other.TryAdd(Span(10, 10));

        Assert.Throws<ArgumentException>(() => other.ApplySplit(plan));
        Assert.Equal([Mark(10, 10, 0)], other.Marks);
    }

    [Fact]
    public void ApplySplit_ThenMapThrough_HalvesFollowTheTextSeparately()
    {
        EditMarkSet marks = CreateSet();
        marks.TryAdd(Span(10, 10));
        marks.ApplySplit(marks.PlanSplit(EditSelection.Caret(0), Text, 15)!);

        marks.MapThrough([Insert(15, "abc")]);

        Assert.Equal([Mark(10, 5, 0), Mark(18, 5, 1)], marks.Marks);
    }
}
