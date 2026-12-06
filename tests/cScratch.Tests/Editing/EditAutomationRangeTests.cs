using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditAutomationRangeTests
{
    [Theory]
    [InlineData(2, 5, 10, 2, 5)]
    [InlineData(-3, 5, 10, 0, 5)]
    [InlineData(2, 50, 10, 2, 10)]
    [InlineData(20, 50, 10, 10, 10)]
    [InlineData(6, 3, 10, 6, 6)]
    public void Clamp_KeepsBothEndsInsideTheTextWithTheStartFirst(int start, int end, int length, int expectedStart, int expectedEnd)
    {
        Assert.Equal(new EditAutomationRange(expectedStart, expectedEnd), new EditAutomationRange(start, end).Clamp(length));
    }

    [Fact]
    public void Clamp_EmptyText_IsTheEmptyRangeAtZero()
    {
        Assert.Equal(EditAutomationRange.At(0), new EditAutomationRange(4, 9).Clamp(0));
    }

    [Fact]
    public void WithEndpoint_StartPastTheEnd_DragsTheEndAlong()
    {
        EditAutomationRange moved = new EditAutomationRange(2, 5).WithEndpoint(EditAutomationEndpoint.Start, 8);

        Assert.Equal(EditAutomationRange.At(8), moved);
    }

    [Fact]
    public void WithEndpoint_EndBeforeTheStart_DragsTheStartAlong()
    {
        EditAutomationRange moved = new EditAutomationRange(4, 7).WithEndpoint(EditAutomationEndpoint.End, 1);

        Assert.Equal(EditAutomationRange.At(1), moved);
    }

    [Fact]
    public void WithEndpoint_InsideTheRange_ChangesOnlyThatEnd()
    {
        EditAutomationRange range = new(2, 9);

        Assert.Equal(new EditAutomationRange(4, 9), range.WithEndpoint(EditAutomationEndpoint.Start, 4));
        Assert.Equal(new EditAutomationRange(2, 6), range.WithEndpoint(EditAutomationEndpoint.End, 6));
    }

    [Fact]
    public void CompareEndpoint_OrdersByPosition()
    {
        EditAutomationRange first = new(2, 5);
        EditAutomationRange second = new(5, 8);

        Assert.True(first.CompareEndpoint(EditAutomationEndpoint.Start, second, EditAutomationEndpoint.Start) < 0);
        Assert.Equal(0, first.CompareEndpoint(EditAutomationEndpoint.End, second, EditAutomationEndpoint.Start));
        Assert.True(second.CompareEndpoint(EditAutomationEndpoint.End, first, EditAutomationEndpoint.End) > 0);
    }

    [Theory]
    [InlineData(0, 10, 4, 8, true, 4, 8)]
    [InlineData(2, 6, 4, 8, true, 4, 6)]
    [InlineData(0, 4, 4, 8, false, 4, 4)]
    [InlineData(0, 3, 4, 8, false, 4, 4)]
    [InlineData(5, 5, 4, 8, true, 5, 5)]
    [InlineData(4, 4, 4, 8, true, 4, 4)]
    [InlineData(8, 8, 4, 8, true, 8, 8)]
    [InlineData(9, 9, 4, 8, false, 9, 9)]
    public void TryIntersect_SharesOnlyRealOverlap(int start, int end, int otherStart, int otherEnd, bool expected, int commonStart, int commonEnd)
    {
        bool found = new EditAutomationRange(start, end).TryIntersect(new EditAutomationRange(otherStart, otherEnd), out EditAutomationRange common);

        Assert.Equal(expected, found);
        if (found)
        {
            Assert.Equal(new EditAutomationRange(commonStart, commonEnd), common);
        }
    }

    [Fact]
    public void ToSelection_RoundTripsThroughFromSelection()
    {
        EditSelection selection = new(3, 4);

        Assert.Equal(selection, EditAutomationRange.FromSelection(selection).ToSelection());
        Assert.Equal(new EditAutomationRange(3, 7), EditAutomationRange.FromSelection(selection));
    }
}
