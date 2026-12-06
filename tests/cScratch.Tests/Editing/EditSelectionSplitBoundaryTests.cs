using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditSelectionSplitBoundaryTests
{
    private const string Grinning = "\U0001F600";
    private const string Family = "\U0001F468\u200D\U0001F469\u200D\U0001F467";
    private const string AcuteE = "e\u0301";

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void Snap_PlainText_KeepsTheIndex(int index)
    {
        Assert.Equal(index, EditSelectionSplitBoundary.Snap("hello", index));
    }

    [Theory]
    [InlineData(-4, 0)]
    [InlineData(99, 5)]
    public void Snap_IndexOutsideText_ClampsToTheText(int index, int expected)
    {
        Assert.Equal(expected, EditSelectionSplitBoundary.Snap("hello", index));
    }

    [Fact]
    public void Snap_EmptyText_ReturnsZero()
    {
        Assert.Equal(0, EditSelectionSplitBoundary.Snap(string.Empty, 3));
    }

    [Fact]
    public void Snap_BetweenSurrogatePairs_KeepsTheIndex()
    {
        string text = "a" + Grinning + Grinning + "b";

        Assert.Equal(3, EditSelectionSplitBoundary.Snap(text, 3));
    }

    [Fact]
    public void Snap_InsideSurrogatePair_MovesToThePairEnd()
    {
        string text = "a" + Grinning + "b";

        Assert.Equal(3, EditSelectionSplitBoundary.Snap(text, 2));
    }

    [Fact]
    public void Snap_InsideCombiningSequence_MovesToTheSequenceEnd()
    {
        string text = "x" + AcuteE + "y";

        Assert.Equal(3, EditSelectionSplitBoundary.Snap(text, 2));
    }

    [Fact]
    public void Snap_InsideLongClusterNearItsStart_MovesToTheStart()
    {
        string text = "a" + Family + "b";

        Assert.Equal(1, EditSelectionSplitBoundary.Snap(text, 3));
    }

    [Fact]
    public void Snap_InsideLongClusterNearItsEnd_MovesToTheEnd()
    {
        string text = "a" + Family + "b";

        Assert.Equal(1 + Family.Length, EditSelectionSplitBoundary.Snap(text, Family.Length - 1));
    }

    [Fact]
    public void Snap_BetweenCarriageReturnAndLineFeed_MovesPastTheBreak()
    {
        Assert.Equal(3, EditSelectionSplitBoundary.Snap("a\r\nb", 2));
    }

    [Fact]
    public void Snap_RightAfterLineFeed_KeepsTheIndex()
    {
        Assert.Equal(2, EditSelectionSplitBoundary.Snap("a\n" + Grinning, 2));
    }

    [Fact]
    public void Snap_OnALaterLine_SnapsWithinThatLine()
    {
        string text = AcuteE + "\n" + AcuteE;

        Assert.Equal(5, EditSelectionSplitBoundary.Snap(text, 4));
    }

    [Fact]
    public void Snap_FarFromTheLineStart_StillSnapsToTheClusterEdge()
    {
        string text = new string('a', 10_000) + Grinning + "b";

        Assert.Equal(10_002, EditSelectionSplitBoundary.Snap(text, 10_001));
    }

    [Fact]
    public void Snap_ThrowsOnNullText()
    {
        Assert.Throws<ArgumentNullException>(() => EditSelectionSplitBoundary.Snap(null!, 0));
    }
}
