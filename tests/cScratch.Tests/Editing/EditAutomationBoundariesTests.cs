using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditAutomationBoundariesTests
{
    private const string WrappedText = "aaa bbb ccc\nxy";
    private const string TwoWordLines = "foo bar\nbaz";
    private const string Smiley = "\U0001F600";

    [Theory]
    [InlineData(EditAutomationUnit.Character)]
    [InlineData(EditAutomationUnit.Word)]
    [InlineData(EditAutomationUnit.Line)]
    [InlineData(EditAutomationUnit.Paragraph)]
    [InlineData(EditAutomationUnit.Document)]
    public void Enclosing_EmptyDocument_IsTheEmptyRangeAtZero(EditAutomationUnit unit)
    {
        EditAutomationDriver driver = new(string.Empty, EditAutomationDriver.WrapFiveCells);

        Assert.Equal(EditAutomationRange.At(0), driver.Boundaries.Enclosing(unit, 0));
        Assert.Equal(0, driver.Boundaries.Next(unit, 0));
        Assert.Equal(0, driver.Boundaries.Previous(unit, 0));
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(11, 11, 12)]
    [InlineData(13, 13, 14)]
    [InlineData(14, 14, 14)]
    public void Enclosing_Character_IsOneCharacterAndTheLineFeedIsOne(int position, int start, int end)
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);

        Assert.Equal(new EditAutomationRange(start, end), driver.Boundaries.Enclosing(EditAutomationUnit.Character, position));
    }

    [Theory]
    [InlineData(1, 1, 3)]
    [InlineData(2, 1, 3)]
    [InlineData(3, 3, 4)]
    public void Enclosing_Character_KeepsASurrogatePairTogether(int position, int start, int end)
    {
        EditAutomationDriver driver = new("a" + Smiley + "b", EditAutomationDriver.NoWrap);

        Assert.Equal(new EditAutomationRange(start, end), driver.Boundaries.Enclosing(EditAutomationUnit.Character, position));
    }

    [Fact]
    public void NextAndPrevious_Character_StepOverASurrogatePairAndALineFeed()
    {
        EditAutomationDriver driver = new("a" + Smiley + "b\nc", EditAutomationDriver.NoWrap);
        EditAutomationBoundaries boundaries = driver.Boundaries;

        Assert.Equal(3, boundaries.Next(EditAutomationUnit.Character, 1));
        Assert.Equal(3, boundaries.Next(EditAutomationUnit.Character, 2));
        Assert.Equal(1, boundaries.Previous(EditAutomationUnit.Character, 3));
        Assert.Equal(1, boundaries.Previous(EditAutomationUnit.Character, 2));
        Assert.Equal(4, boundaries.Next(EditAutomationUnit.Character, 3));
        Assert.Equal(5, boundaries.Next(EditAutomationUnit.Character, 4));
        Assert.Equal(4, boundaries.Previous(EditAutomationUnit.Character, 5));
        Assert.Equal(6, boundaries.Next(EditAutomationUnit.Character, 6));
        Assert.Equal(0, boundaries.Previous(EditAutomationUnit.Character, 1));
        Assert.Equal(0, boundaries.Previous(EditAutomationUnit.Character, 0));
    }

    [Fact]
    public void Enclosing_Character_CombiningMarkStaysWithItsBase()
    {
        EditAutomationDriver driver = new("éx", EditAutomationDriver.NoWrap);

        Assert.Equal(new EditAutomationRange(0, 2), driver.Boundaries.Enclosing(EditAutomationUnit.Character, 0));
        Assert.Equal(new EditAutomationRange(0, 2), driver.Boundaries.Enclosing(EditAutomationUnit.Character, 1));
        Assert.Equal(new EditAutomationRange(2, 3), driver.Boundaries.Enclosing(EditAutomationUnit.Character, 2));
        Assert.Equal(0, driver.Boundaries.Previous(EditAutomationUnit.Character, 2));
    }

    [Theory]
    [InlineData(0, 0, 4)]
    [InlineData(3, 0, 4)]
    [InlineData(4, 4, 7)]
    [InlineData(6, 4, 7)]
    [InlineData(7, 7, 8)]
    [InlineData(8, 8, 11)]
    [InlineData(10, 8, 11)]
    [InlineData(11, 11, 11)]
    public void Enclosing_Word_HoldsTheSpacesAfterItAndTheLineFeedStandsAlone(int position, int start, int end)
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);

        Assert.Equal(new EditAutomationRange(start, end), driver.Boundaries.Enclosing(EditAutomationUnit.Word, position));
    }

    [Fact]
    public void NextAndPrevious_Word_WalkTheWordStarts()
    {
        EditAutomationDriver driver = new(TwoWordLines, EditAutomationDriver.NoWrap);
        EditAutomationBoundaries boundaries = driver.Boundaries;

        Assert.Equal(new[] { 4, 7, 8, 11, 11 }, new[] { 0, 4, 7, 8, 11 }.Select(position => boundaries.Next(EditAutomationUnit.Word, position)));
        Assert.Equal(new[] { 0, 0, 4, 7, 8 }, new[] { 0, 4, 7, 8, 11 }.Select(position => boundaries.Previous(EditAutomationUnit.Word, position)));
        Assert.Equal(4, boundaries.Previous(EditAutomationUnit.Word, 5));
        Assert.Equal(4, boundaries.Next(EditAutomationUnit.Word, 2));
    }

    [Fact]
    public void Enclosing_Word_PunctuationAndLeadingSpacesAreWordsOfTheirOwn()
    {
        EditAutomationDriver dotted = new("foo.bar", EditAutomationDriver.NoWrap);
        EditAutomationDriver indented = new("  foo", EditAutomationDriver.NoWrap);

        Assert.Equal(new EditAutomationRange(3, 4), dotted.Boundaries.Enclosing(EditAutomationUnit.Word, 3));
        Assert.Equal(new EditAutomationRange(4, 7), dotted.Boundaries.Enclosing(EditAutomationUnit.Word, 6));
        Assert.Equal(new EditAutomationRange(0, 2), indented.Boundaries.Enclosing(EditAutomationUnit.Word, 1));
        Assert.Equal(new EditAutomationRange(2, 5), indented.Boundaries.Enclosing(EditAutomationUnit.Word, 2));
    }

    [Theory]
    [InlineData(0, 0, 4)]
    [InlineData(4, 4, 8)]
    [InlineData(5, 4, 8)]
    [InlineData(10, 8, 12)]
    [InlineData(11, 8, 12)]
    [InlineData(12, 12, 14)]
    [InlineData(14, 12, 14)]
    public void Enclosing_Line_IsTheVisualRowAndTheLastRowOfAParagraphHoldsItsLineFeed(int position, int start, int end)
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);

        Assert.Equal(new EditAutomationRange(start, end), driver.Boundaries.Enclosing(EditAutomationUnit.Line, position));
    }

    [Fact]
    public void NextAndPrevious_Line_StepFromRowToRow()
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);
        EditAutomationBoundaries boundaries = driver.Boundaries;

        Assert.Equal(new[] { 4, 8, 12, 14, 14 }, new[] { 0, 5, 9, 12, 14 }.Select(position => boundaries.Next(EditAutomationUnit.Line, position)));
        Assert.Equal(new[] { 0, 0, 4, 8, 12 }, new[] { 4, 3, 5, 12, 14 }.Select(position => boundaries.Previous(EditAutomationUnit.Line, position)));
        Assert.Equal(0, boundaries.Previous(EditAutomationUnit.Line, 0));
    }

    [Fact]
    public void Enclosing_Line_TrailingEmptyParagraphIsARowOfItsOwn()
    {
        EditAutomationDriver driver = new("ab\n", EditAutomationDriver.WrapFiveCells);

        Assert.Equal(new EditAutomationRange(0, 3), driver.Boundaries.Enclosing(EditAutomationUnit.Line, 2));
        Assert.Equal(new EditAutomationRange(3, 3), driver.Boundaries.Enclosing(EditAutomationUnit.Line, 3));
        Assert.Equal(0, driver.Boundaries.Previous(EditAutomationUnit.Line, 3));
    }

    [Theory]
    [InlineData(0, 0, 12)]
    [InlineData(5, 0, 12)]
    [InlineData(11, 0, 12)]
    [InlineData(12, 12, 14)]
    [InlineData(14, 12, 14)]
    public void Enclosing_Paragraph_IsTheDocumentLineWithItsLineFeed(int position, int start, int end)
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);

        Assert.Equal(new EditAutomationRange(start, end), driver.Boundaries.Enclosing(EditAutomationUnit.Paragraph, position));
    }

    [Fact]
    public void NextAndPrevious_Paragraph_StepFromLineToLine()
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);
        EditAutomationBoundaries boundaries = driver.Boundaries;

        Assert.Equal(12, boundaries.Next(EditAutomationUnit.Paragraph, 5));
        Assert.Equal(14, boundaries.Next(EditAutomationUnit.Paragraph, 13));
        Assert.Equal(14, boundaries.Next(EditAutomationUnit.Paragraph, 14));
        Assert.Equal(0, boundaries.Previous(EditAutomationUnit.Paragraph, 5));
        Assert.Equal(0, boundaries.Previous(EditAutomationUnit.Paragraph, 12));
        Assert.Equal(12, boundaries.Previous(EditAutomationUnit.Paragraph, 13));
        Assert.Equal(12, boundaries.Previous(EditAutomationUnit.Paragraph, 14));
    }

    [Fact]
    public void Document_IsTheWholeText()
    {
        EditAutomationDriver driver = new(WrappedText, EditAutomationDriver.WrapFiveCells);

        Assert.Equal(new EditAutomationRange(0, 14), driver.Boundaries.Enclosing(EditAutomationUnit.Document, 6));
        Assert.Equal(14, driver.Boundaries.Next(EditAutomationUnit.Document, 6));
        Assert.Equal(0, driver.Boundaries.Previous(EditAutomationUnit.Document, 6));
    }

    [Fact]
    public void Enclosing_PositionOutsideTheText_IsClamped()
    {
        EditAutomationDriver driver = new("ab", EditAutomationDriver.NoWrap);

        Assert.Equal(EditAutomationRange.At(2), driver.Boundaries.Enclosing(EditAutomationUnit.Word, 99));
        Assert.Equal(new EditAutomationRange(0, 2), driver.Boundaries.Enclosing(EditAutomationUnit.Word, -5));
        Assert.Equal(2, driver.Boundaries.Next(EditAutomationUnit.Character, 99));
    }

    [Fact]
    public void Enclosing_Word_InAMillionCharacterLine_LooksOnlyAtTheTextAroundThePosition()
    {
        string text = string.Concat(Enumerable.Repeat("word ", 200_000));
        EditAutomationDriver driver = new(text, EditAutomationDriver.NoWrap);

        Assert.Equal(new EditAutomationRange(500_000, 500_005), driver.Boundaries.Enclosing(EditAutomationUnit.Word, 500_002));
        Assert.Equal(500_005, driver.Boundaries.Next(EditAutomationUnit.Word, 500_000));
        Assert.Equal(499_995, driver.Boundaries.Previous(EditAutomationUnit.Word, 500_000));
        Assert.Equal(new EditAutomationRange(500_001, 500_002), driver.Boundaries.Enclosing(EditAutomationUnit.Character, 500_001));
    }
}
