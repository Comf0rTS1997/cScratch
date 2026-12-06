using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditAutomationWindowTests
{
    private const int LongLine = 10_000;
    private const string Smiley = "\U0001F600";

    [Fact]
    public void Around_ShortLine_IsTheWholeLineWithoutItsLineFeed()
    {
        EditDocument document = CreateDocument("ab\ncde\nf");

        EditAutomationWindow window = EditAutomationWindow.Around(document, 4);

        Assert.Equal(new EditAutomationWindow("cde", 3), window);
    }

    [Fact]
    public void Around_PositionAtALineFeed_ReachesTheEndOfItsLine()
    {
        EditDocument document = CreateDocument("ab\ncde");

        Assert.Equal(new EditAutomationWindow("ab", 0), EditAutomationWindow.Around(document, 2));
    }

    [Fact]
    public void Around_EmptyDocument_IsEmpty()
    {
        EditDocument document = CreateDocument(string.Empty);

        Assert.Equal(new EditAutomationWindow(string.Empty, 0), EditAutomationWindow.Around(document, 0));
    }

    [Fact]
    public void Around_LongLine_ReadsOnlyTheTextOnEachSideOfThePosition()
    {
        EditDocument document = CreateDocument(new string('a', LongLine));

        EditAutomationWindow middle = EditAutomationWindow.Around(document, 5_000);
        EditAutomationWindow first = EditAutomationWindow.Around(document, 0);
        EditAutomationWindow last = EditAutomationWindow.Around(document, LongLine);

        Assert.Equal(2 * EditAutomationWindow.MaxSideLength, middle.Text.Length);
        Assert.Equal(5_000 - EditAutomationWindow.MaxSideLength, middle.Start);
        Assert.Equal(EditAutomationWindow.MaxSideLength, first.Text.Length);
        Assert.Equal(EditAutomationWindow.MaxSideLength, last.Text.Length);
        Assert.Equal(LongLine - EditAutomationWindow.MaxSideLength, last.Start);
    }

    [Fact]
    public void Around_StartingInsideASurrogatePair_IncludesTheWholePair()
    {
        string text = new string('a', 1_500) + Smiley + new string('a', 2_500);
        EditDocument document = CreateDocument(text);

        EditAutomationWindow window = EditAutomationWindow.Around(document, 1_501 + EditAutomationWindow.MaxSideLength);

        Assert.Equal(1_500, window.Start);
        Assert.False(char.IsLowSurrogate(window.Text[0]));
    }

    [Fact]
    public void Around_EndingInsideASurrogatePair_IncludesTheWholePair()
    {
        string text = new string('a', 3_000) + Smiley + new string('a', 1_000);
        EditDocument document = CreateDocument(text);

        EditAutomationWindow window = EditAutomationWindow.Around(document, 3_000 - EditAutomationWindow.MaxSideLength + 1);

        Assert.False(char.IsHighSurrogate(window.Text[^1]));
        Assert.Equal(3_002, window.Start + window.Text.Length);
    }

    private static EditDocument CreateDocument(string text)
    {
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, TimeProvider.System));
        document.Reset(text);
        return document;
    }
}
