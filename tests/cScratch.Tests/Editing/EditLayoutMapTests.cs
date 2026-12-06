using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditLayoutMapTests
{
    private const double WrapWidth = 100;

    private readonly EditFakeMeasurer measurer = new();
    private readonly EditDocument document = new(new EditHistory(EditHistoryOptions.Default, TimeProvider.System));

    [Fact]
    public void Constructor_UnmeasuredParagraphs_AreEstimatedWithoutMeasuring()
    {
        document.Reset(string.Join("\n", Enumerable.Repeat(new string('a', 25), 10_000)));
        EditLayoutMap map = Create(WrapWidth);

        double top = map.GetParagraphTop(9_999);

        Assert.Equal(0, measurer.MeasureCalls);
        Assert.Equal(9_999 * 3 * EditFakeMeasurer.RowHeight, top);
    }

    [Fact]
    public void GetLayout_WhenTheEstimateWasWrong_RaisesHeightChanged()
    {
        document.Reset("aaaaaa bbbbbb cccccc dddddd");
        EditLayoutMap map = Create(WrapWidth);
        EditParagraphHeightChangedEventArgs? raised = null;
        map.HeightChanged += (_, e) => raised = e;
        double before = map.TotalHeight;

        EditParagraphLayout layout = map.GetLayout(0);

        Assert.Equal(layout.Height, map.TotalHeight);
        Assert.NotNull(raised);
        Assert.Equal(before, raised.OldHeight);
        Assert.Equal(layout.Height, raised.NewHeight);
    }

    [Fact]
    public void GetLayout_SecondCall_UsesTheCache()
    {
        document.Reset("abc\ndef");
        EditLayoutMap map = Create(WrapWidth);

        map.GetLayout(0);
        map.GetLayout(0);

        Assert.Equal(1, measurer.MeasureCalls);
    }

    [Fact]
    public void Edit_InsideAParagraph_InvalidatesOnlyThatParagraph()
    {
        document.Reset("abc\ndef");
        EditLayoutMap map = Create(WrapWidth);
        map.GetLayout(0);
        map.GetLayout(1);
        int calls = measurer.MeasureCalls;

        document.RecordTyped(new EditChange(1, string.Empty, "X"), EditSelection.Caret(2));
        map.GetLayout(0);
        map.GetLayout(1);

        Assert.Equal(calls + 1, measurer.MeasureCalls);
    }

    [Fact]
    public void Edit_InsertingALineFeed_ShiftsTheParagraphsBelow()
    {
        document.Reset("abc\ndef");
        EditLayoutMap map = Create(WrapWidth);

        document.RecordTyped(new EditChange(2, string.Empty, "\n"), EditSelection.Caret(3));

        Assert.Equal(3, map.ParagraphCount);
        Assert.Equal(2 * EditFakeMeasurer.RowHeight, map.GetParagraphTop(2));
        Assert.Equal("def", document.GetLineText(2));
    }

    [Fact]
    public void Edit_ReplacingEverything_RebuildsTheHeights()
    {
        document.Reset("a\nb\nc");
        EditLayoutMap map = Create(WrapWidth);

        document.ApplyProgrammatic([new EditChange(0, "a\nb\nc", "x\ny")], EditSelection.Caret(0));

        Assert.Equal(2, map.ParagraphCount);
        Assert.Equal(2 * EditFakeMeasurer.RowHeight, map.TotalHeight);
    }

    [Fact]
    public void GetPoint_ReturnsTheDocumentCoordinatesOfAPosition()
    {
        document.Reset("aaa bbb ccc\nxy");
        EditLayoutMap map = Create(50);

        EditLayoutPoint inFirst = map.GetPoint(5, false);
        EditLayoutPoint inLast = map.GetPoint(14, false);

        Assert.Equal(new EditLayoutPoint(0, 1, 10, 20, 20), inFirst);
        Assert.Equal(1, inLast.Paragraph);
        Assert.Equal(60, inLast.Y);
        Assert.Equal(20, inLast.X);
    }

    [Fact]
    public void GetPoint_UpstreamAtRowStart_StaysOnThePreviousRow()
    {
        document.Reset("aaa bbb ccc");
        EditLayoutMap map = Create(50);

        EditLayoutPoint point = map.GetPoint(4, true);

        Assert.Equal(0, point.Row);
        Assert.Equal(40, point.X);
    }

    [Fact]
    public void HitTest_FindsThePositionUnderAPoint()
    {
        document.Reset("abc\ndef");
        EditLayoutMap map = Create(WrapWidth);

        Assert.Equal(new EditHitResult(5, false), map.HitTest(14, 25));
        Assert.Equal(new EditHitResult(1, false), map.HitTest(6, 5));
    }

    [Fact]
    public void HitTest_BelowTheText_IsTheEndOfTheDocument()
    {
        document.Reset("abc\ndef");
        EditLayoutMap map = Create(WrapWidth);

        Assert.Equal(new EditHitResult(7, false), map.HitTest(0, 1000));
    }

    [Fact]
    public void MoveByRows_WithinAndAcrossParagraphs()
    {
        document.Reset("aaa bbb ccc\nxy\nlast");
        EditLayoutMap map = Create(50);

        EditHitResult down = map.MoveByRows(1, false, 10, 1);
        EditHitResult downTwice = map.MoveByRows(1, false, 10, 3);
        EditHitResult up = map.MoveByRows(15, false, 10, -3);

        Assert.Equal(new EditHitResult(5, false), down);
        Assert.Equal(new EditHitResult(13, false), downTwice);
        Assert.Equal(new EditHitResult(5, false), up);
    }

    [Fact]
    public void MoveByRows_PastTheEnds_GoesToTheDocumentStartOrEnd()
    {
        document.Reset("ab\ncd");
        EditLayoutMap map = Create(WrapWidth);

        Assert.Equal(new EditHitResult(5, false), map.MoveByRows(4, false, 10, 5));
        Assert.Equal(new EditHitResult(0, false), map.MoveByRows(1, false, 10, -5));
    }

    [Fact]
    public void GetRowBounds_GivesTheRowEdges()
    {
        document.Reset("aaa bbb ccc\nxy");
        EditLayoutMap map = Create(50);

        Assert.Equal(new EditRowBounds(4, 8, false), map.GetRowBounds(5, false));
        Assert.Equal(new EditRowBounds(8, 11, true), map.GetRowBounds(10, false));
        Assert.Equal(new EditRowBounds(0, 4, false), map.GetRowBounds(4, true));
    }

    [Fact]
    public void Reset_WithNewOptions_ForgetsTheMeasurements()
    {
        document.Reset("aaa bbb ccc");
        EditLayoutMap map = Create(WrapWidth);
        map.GetLayout(0);

        map.Reset(new EditLayoutOptions(50, 4, false));

        Assert.Equal(3 * EditFakeMeasurer.RowHeight, map.TotalHeight);
        Assert.Equal(3, map.GetLayout(0).RowCount);
    }

    [Fact]
    public void ContentWidth_WithoutWrapping_FollowsTheLongestLine()
    {
        document.Reset("ab\nabcdefgh\nabc");
        EditLayoutMap map = Create(0);

        Assert.Equal(8 * EditFakeMeasurer.CellWidth, map.ContentWidth);
    }

    [Fact]
    public void Prune_OverTheBudget_DropsFarAwayLayouts()
    {
        document.Reset(string.Join("\n", Enumerable.Repeat(new string('a', 500_000), 5)));
        EditLayoutMap map = Create(0);
        for (int paragraph = 0; paragraph < 5; paragraph++)
        {
            map.GetLayout(paragraph);
        }

        int calls = measurer.MeasureCalls;
        map.Prune(4, 4);
        map.GetLayout(4);
        map.GetLayout(0);

        Assert.Equal(calls + 1, measurer.MeasureCalls);
    }

    private EditLayoutMap Create(double wrapWidth)
    {
        return new EditLayoutMap(document, measurer, new EditLayoutOptions(wrapWidth, 4, false));
    }
}
