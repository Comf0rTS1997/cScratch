using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditMotionTests
{
    [Theory]
    [InlineData("foo bar", 0, 4)]
    [InlineData("foo bar", 2, 4)]
    [InlineData("foo   bar", 3, 6)]
    [InlineData("foo.bar", 0, 3)]
    [InlineData("foo.bar", 3, 4)]
    [InlineData("foo bar", 4, 7)]
    [InlineData("foo bar", 7, 7)]
    public void NextWordColumn_MovesToTheStartOfTheNextWord(string line, int column, int expected)
    {
        Assert.Equal(expected, EditMotion.NextWordColumn(line, column));
    }

    [Theory]
    [InlineData("foo bar", 7, 4)]
    [InlineData("foo bar", 4, 0)]
    [InlineData("foo bar", 5, 4)]
    [InlineData("foo   bar", 6, 0)]
    [InlineData("foo.bar", 4, 3)]
    [InlineData("foo bar", 0, 0)]
    [InlineData("  foo", 2, 0)]
    public void PreviousWordColumn_MovesToTheStartOfThePreviousWord(string line, int column, int expected)
    {
        Assert.Equal(expected, EditMotion.PreviousWordColumn(line, column));
    }

    [Fact]
    public void NextWord_AtLineEnd_StepsOverTheLineFeed()
    {
        EditDocument document = CreateDocument("ab\ncd");

        Assert.Equal(3, EditMotion.NextWord(document, 2));
        Assert.Equal(5, EditMotion.NextWord(document, 3));
    }

    [Fact]
    public void PreviousWord_AtLineStart_StepsOverTheLineFeed()
    {
        EditDocument document = CreateDocument("ab\ncd");

        Assert.Equal(2, EditMotion.PreviousWord(document, 3));
    }

    [Fact]
    public void NextCluster_SurrogatePair_MovesOverBothUnits()
    {
        EditDocument document = CreateDocument("a\U0001F600b");

        Assert.Equal(1, EditMotion.NextCluster(document, 0));
        Assert.Equal(3, EditMotion.NextCluster(document, 1));
        Assert.Equal(1, EditMotion.PreviousCluster(document, 3));
    }

    [Fact]
    public void NextCluster_CombiningMark_StaysWithItsBase()
    {
        EditDocument document = CreateDocument("éx");

        Assert.Equal(2, EditMotion.NextCluster(document, 0));
        Assert.Equal(0, EditMotion.PreviousCluster(document, 2));
    }

    [Fact]
    public void NextCluster_AtTheEndOfTheDocument_StaysAtTheEnd()
    {
        EditDocument document = CreateDocument("ab");

        Assert.Equal(2, EditMotion.NextCluster(document, 2));
        Assert.Equal(0, EditMotion.PreviousCluster(document, 0));
    }

    [Fact]
    public void WordAt_SelectsTheRunUnderThePosition()
    {
        EditDocument document = CreateDocument("foo  bar.baz");

        Assert.Equal(new EditSelection(0, 3), EditMotion.WordAt(document, 1));
        Assert.Equal(new EditSelection(3, 2), EditMotion.WordAt(document, 3));
        Assert.Equal(new EditSelection(5, 3), EditMotion.WordAt(document, 6));
        Assert.Equal(new EditSelection(8, 1), EditMotion.WordAt(document, 8));
    }

    [Fact]
    public void WordAt_PastTheLineEnd_SelectsTheLastRun()
    {
        EditDocument document = CreateDocument("foo bar\nnext");

        Assert.Equal(new EditSelection(4, 3), EditMotion.WordAt(document, 7));
    }

    [Fact]
    public void LineAt_IncludesTheLineFeed()
    {
        EditDocument document = CreateDocument("ab\ncd\nef");

        Assert.Equal(new EditSelection(3, 3), EditMotion.LineAt(document, 4));
        Assert.Equal(new EditSelection(6, 2), EditMotion.LineAt(document, 7));
    }

    private static EditDocument CreateDocument(string text)
    {
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, TimeProvider.System));
        document.Reset(text);
        return document;
    }
}
