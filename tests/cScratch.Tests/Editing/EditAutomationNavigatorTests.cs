using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditAutomationNavigatorTests
{
    private const string WrappedText = "aaa bbb ccc\nxy";
    private const string TwoWordLines = "foo bar\nbaz";
    private const string Smiley = "\U0001F600";

    [Fact]
    public void Expand_ShortRange_GrowsToTheUnit()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        Assert.Equal(new EditAutomationRange(4, 7), driver.Navigator.Expand(new EditAutomationRange(5, 6), EditAutomationUnit.Word));
        Assert.Equal(new EditAutomationRange(4, 7), driver.Navigator.Expand(EditAutomationRange.At(5), EditAutomationUnit.Word));
    }

    [Fact]
    public void Expand_LongRange_ShrinksToTheUnitAtItsStart()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        Assert.Equal(new EditAutomationRange(0, 1), driver.Navigator.Expand(new EditAutomationRange(0, 9), EditAutomationUnit.Character));
        Assert.Equal(new EditAutomationRange(0, 8), driver.Navigator.Expand(new EditAutomationRange(2, 9), EditAutomationUnit.Paragraph));
    }

    [Fact]
    public void Expand_Document_IsTheWholeText()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        Assert.Equal(new EditAutomationRange(0, 11), driver.Navigator.Expand(EditAutomationRange.At(5), EditAutomationUnit.Document));
    }

    [Fact]
    public void Expand_RangeThatOutlivedAnEdit_IsClampedFirst()
    {
        EditAutomationDriver driver = new("ab", EditAutomationDriver.NoWrap);

        Assert.Equal(EditAutomationRange.At(2), driver.Navigator.Expand(new EditAutomationRange(10, 20), EditAutomationUnit.Character));
    }

    [Fact]
    public void Move_EmptyRange_StaysEmptyAndLandsOnTheNextUnitStart()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.Move(EditAutomationRange.At(5), EditAutomationUnit.Word, 1);

        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(7), 1), result);
    }

    [Fact]
    public void Move_EmptyRangeBackward_LandsOnTheStartOfTheUnitItIsIn()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(4), -1), driver.Navigator.Move(EditAutomationRange.At(5), EditAutomationUnit.Word, -1));
        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(0), -2), driver.Navigator.Move(EditAutomationRange.At(5), EditAutomationUnit.Word, -2));
        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(0), -2), driver.Navigator.Move(EditAutomationRange.At(5), EditAutomationUnit.Word, -9));
    }

    [Fact]
    public void Move_EmptyRange_CanReachTheEndOfTheText()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.Move(EditAutomationRange.At(8), EditAutomationUnit.Word, 4);

        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(11), 1), result);
    }

    [Fact]
    public void Move_WordRange_BecomesTheNextWord()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult first = driver.Navigator.Move(new EditAutomationRange(4, 7), EditAutomationUnit.Word, 1);
        EditAutomationMoveResult second = driver.Navigator.Move(first.Range, EditAutomationUnit.Word, 1);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(7, 8), 1), first);
        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(8, 11), 1), second);
    }

    [Fact]
    public void Move_WordRange_NeverLandsOnTheEmptyEnd()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.Move(new EditAutomationRange(8, 11), EditAutomationUnit.Word, 1);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(8, 11), 0), result);
    }

    [Fact]
    public void Move_PastTheEnd_ReportsHowFarItGot()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.Move(new EditAutomationRange(0, 4), EditAutomationUnit.Word, 5);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(8, 11), 3), result);
    }

    [Fact]
    public void Move_BackwardFromTheFirstUnit_MovesNothing()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.Move(new EditAutomationRange(0, 4), EditAutomationUnit.Word, -3);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(0, 4), 0), result);
    }

    [Fact]
    public void Move_ZeroCount_ChangesNothing()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.Move(new EditAutomationRange(5, 6), EditAutomationUnit.Word, 0);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(5, 6), 0), result);
    }

    [Fact]
    public void Move_RangeInsideAUnit_StartsFromTheUnitStart()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.Move(new EditAutomationRange(5, 6), EditAutomationUnit.Word, -1);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(0, 4), -1), result);
    }

    [Fact]
    public void Move_Character_StepsOverASurrogatePair()
    {
        EditAutomationDriver driver = new("a" + Smiley + "b", EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.Move(new EditAutomationRange(0, 1), EditAutomationUnit.Character, 1);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(1, 3), 1), result);
    }

    [Fact]
    public void Move_Line_FollowsTheVisualRows()
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);
        EditAutomationNavigator navigator = driver.Navigator;

        EditAutomationMoveResult second = navigator.Move(new EditAutomationRange(0, 4), EditAutomationUnit.Line, 1);
        EditAutomationMoveResult third = navigator.Move(second.Range, EditAutomationUnit.Line, 1);
        EditAutomationMoveResult fourth = navigator.Move(third.Range, EditAutomationUnit.Line, 1);
        EditAutomationMoveResult beyond = navigator.Move(fourth.Range, EditAutomationUnit.Line, 1);

        Assert.Equal(new EditAutomationRange(4, 8), second.Range);
        Assert.Equal(new EditAutomationRange(8, 12), third.Range);
        Assert.Equal(new EditAutomationRange(12, 14), fourth.Range);
        Assert.Equal(0, beyond.UnitsMoved);
    }

    [Fact]
    public void Move_Paragraph_FollowsTheDocumentLines()
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);

        EditAutomationMoveResult result = driver.Navigator.Move(new EditAutomationRange(0, 12), EditAutomationUnit.Paragraph, 1);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(12, 14), 1), result);
    }

    [Fact]
    public void Move_Document_HasNowhereToGo()
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);

        Assert.Equal(0, driver.Navigator.Move(new EditAutomationRange(0, 14), EditAutomationUnit.Document, 1).UnitsMoved);
        Assert.Equal(0, driver.Navigator.Move(new EditAutomationRange(0, 14), EditAutomationUnit.Document, -1).UnitsMoved);
    }

    [Fact]
    public void Move_EmptyDocument_MovesNothing()
    {
        EditAutomationDriver driver = new(string.Empty, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.Move(EditAutomationRange.At(0), EditAutomationUnit.Character, 3);

        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(0), 0), result);
    }

    [Fact]
    public void Move_MoreUnitsThanExist_StopsWithoutLoopingThroughTheCount()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult forward = driver.Navigator.Move(EditAutomationRange.At(0), EditAutomationUnit.Character, int.MaxValue);
        EditAutomationMoveResult backward = driver.Navigator.Move(EditAutomationRange.At(11), EditAutomationUnit.Character, int.MinValue);

        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(11), 11), forward);
        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(0), -11), backward);
    }

    [Fact]
    public void MoveEndpoint_End_GrowsTheRangeByWholeUnits()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.MoveEndpoint(new EditAutomationRange(4, 7), EditAutomationEndpoint.End, EditAutomationUnit.Word, 1);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(4, 8), 1), result);
    }

    [Fact]
    public void MoveEndpoint_StartBackward_GrowsTheRangeToTheLeft()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.MoveEndpoint(new EditAutomationRange(4, 7), EditAutomationEndpoint.Start, EditAutomationUnit.Word, -1);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(0, 7), -1), result);
    }

    [Fact]
    public void MoveEndpoint_StartPastTheEnd_TurnsTheRangeEmptyThere()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.MoveEndpoint(new EditAutomationRange(4, 7), EditAutomationEndpoint.Start, EditAutomationUnit.Word, 3);

        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(11), 3), result);
    }

    [Fact]
    public void MoveEndpoint_EndBeforeTheStart_TurnsTheRangeEmptyThere()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.MoveEndpoint(new EditAutomationRange(4, 7), EditAutomationEndpoint.End, EditAutomationUnit.Character, -5);

        Assert.Equal(new EditAutomationMoveResult(EditAutomationRange.At(2), -5), result);
    }

    [Fact]
    public void MoveEndpoint_PastTheEnd_StopsAtTheEndOfTheText()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.MoveEndpoint(new EditAutomationRange(4, 7), EditAutomationEndpoint.End, EditAutomationUnit.Word, 100);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(4, 11), 2), result);
    }

    [Fact]
    public void MoveEndpoint_Character_StepsOverASurrogatePair()
    {
        EditAutomationDriver driver = new("a" + Smiley + "b", EditAutomationDriver.NoWrap);

        EditAutomationMoveResult result = driver.Navigator.MoveEndpoint(new EditAutomationRange(0, 1), EditAutomationEndpoint.End, EditAutomationUnit.Character, 1);

        Assert.Equal(new EditAutomationMoveResult(new EditAutomationRange(0, 3), 1), result);
    }

    [Theory]
    [InlineData(2, 9, new[] { 2, 4, 4, 8, 8, 9 })]
    [InlineData(10, 13, new[] { 10, 11, 12, 13 })]
    [InlineData(5, 5, new[] { 5, 5 })]
    [InlineData(0, 14, new[] { 0, 4, 4, 8, 8, 11, 12, 14 })]
    public void SplitIntoRows_GivesOnePiecePerRow(int start, int end, int[] expected)
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);

        EditAutomationRange[] pieces = driver.Navigator.SplitIntoRows(new EditAutomationRange(start, end), new EditAutomationRange(0, 14));

        Assert.Equal(expected, pieces.SelectMany(piece => new[] { piece.Start, piece.End }));
    }

    [Fact]
    public void SplitIntoRows_OnlyTheVisiblePartIsSplit()
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);

        EditAutomationRange[] pieces = driver.Navigator.SplitIntoRows(new EditAutomationRange(0, 14), new EditAutomationRange(4, 12));

        Assert.Equal(new[] { new EditAutomationRange(4, 8), new EditAutomationRange(8, 11) }, pieces);
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(0, 4)]
    [InlineData(13, 14)]
    public void SplitIntoRows_RangeOutsideTheVisiblePart_GivesNothing(int start, int end)
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);

        EditAutomationRange[] pieces = driver.Navigator.SplitIntoRows(new EditAutomationRange(start, end), new EditAutomationRange(4, 13));

        Assert.Empty(pieces);
    }

    [Fact]
    public void SplitIntoRows_EmptyParagraphInTheMiddle_GivesAnEmptyPiece()
    {
        EditAutomationDriver driver = new("a\n\nb", EditAutomationDriver.WrapFiveCells);

        EditAutomationRange[] pieces = driver.Navigator.SplitIntoRows(new EditAutomationRange(0, 4), new EditAutomationRange(0, 4));

        Assert.Equal(new[] { new EditAutomationRange(0, 1), new EditAutomationRange(2, 2), new EditAutomationRange(3, 4) }, pieces);
    }
}
