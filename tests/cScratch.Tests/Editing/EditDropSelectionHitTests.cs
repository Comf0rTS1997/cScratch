using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditDropSelectionHitTests
{
    private static readonly EditSelection Selected = new(4, 6);

    [Theory]
    [InlineData(3)]
    [InlineData(11)]
    public void IsInside_PositionOutsideTheSelection_IsFalse(int position)
    {
        Assert.False(EditDropSelectionHit.IsInside(Selected, new EditHitResult(position, false), 50, 50));
    }

    [Fact]
    public void IsInside_PositionInsideTheSelection_IsTrue()
    {
        Assert.True(EditDropSelectionHit.IsInside(Selected, new EditHitResult(7, false), 10, 90));
    }

    [Fact]
    public void IsInside_EmptySelection_IsFalse()
    {
        Assert.False(EditDropSelectionHit.IsInside(EditSelection.Caret(4), new EditHitResult(4, false), 50, 50));
    }

    [Theory]
    [InlineData(50.0, true)]
    [InlineData(52.0, true)]
    [InlineData(48.0, false)]
    public void IsInside_AtTheStart_NeedsThePointerOnTheSelectedSide(double pointerX, bool expected)
    {
        Assert.Equal(expected, EditDropSelectionHit.IsInside(Selected, new EditHitResult(4, false), pointerX, 50));
    }

    [Fact]
    public void IsInside_AtTheStartOfAWrappedRowEnd_IsFalse()
    {
        Assert.False(EditDropSelectionHit.IsInside(Selected, new EditHitResult(4, true), 200, 150));
    }

    [Theory]
    [InlineData(80.0, true)]
    [InlineData(78.0, true)]
    [InlineData(82.0, false)]
    public void IsInside_AtTheEnd_NeedsThePointerOnTheSelectedSide(double pointerX, bool expected)
    {
        Assert.Equal(expected, EditDropSelectionHit.IsInside(Selected, new EditHitResult(10, false), pointerX, 80));
    }

    [Fact]
    public void IsInside_SingleCharacterSelection_IsTrueOnBothHalves()
    {
        EditSelection single = new(4, 1);

        Assert.True(EditDropSelectionHit.IsInside(single, new EditHitResult(4, false), 51, 50));
        Assert.True(EditDropSelectionHit.IsInside(single, new EditHitResult(5, false), 59, 60));
    }
}
