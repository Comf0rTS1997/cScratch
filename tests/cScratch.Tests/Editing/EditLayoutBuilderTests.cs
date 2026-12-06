using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditLayoutBuilderTests
{
    private const double NoWrap = 0;

    private readonly EditFakeMeasurer measurer = new();

    [Fact]
    public void Build_EmptyText_HasOneEmptyRowOfLineHeight()
    {
        EditParagraphLayout layout = Build(string.Empty, NoWrap);

        Assert.Equal(1, layout.RowCount);
        Assert.Equal(EditFakeMeasurer.RowHeight, layout.Height);
        Assert.Empty(layout.GetClusters(0).ToArray());
    }

    [Fact]
    public void Build_PlainText_PlacesClustersOneAfterAnother()
    {
        EditParagraphLayout layout = Build("abc", NoWrap);

        Assert.Equal(1, layout.RowCount);
        Assert.Equal(30, layout.GetRow(0).Width);
        Assert.Equal([0.0, 10.0, 20.0], layout.GetClusters(0).ToArray().Select(cluster => cluster.X));
    }

    [Fact]
    public void Build_Tab_HasTheSameWidthWhereverItSits()
    {
        EditParagraphLayout atStart = Build("\tb", NoWrap, 4, false);
        EditParagraphLayout inside = Build("ab\tc", NoWrap, 4, false);

        Assert.Equal(40, atStart.GetClusters(0)[0].Width);
        Assert.Equal(40, inside.GetClusters(0)[2].Width);
        Assert.Equal(60, inside.GetClusters(0)[3].X);
    }

    [Fact]
    public void Build_TabsAlignedToStops_EndAtTheNextStop()
    {
        EditParagraphLayout layout = Build("ab\tc", NoWrap, 4, true);

        Assert.Equal(20, layout.GetClusters(0)[2].Width);
        Assert.Equal(40, layout.GetClusters(0)[3].X);
    }

    [Fact]
    public void Build_TabsAlignedToStops_OnAStopTakeTheFullWidth()
    {
        EditParagraphLayout layout = Build("abcd\te", NoWrap, 4, true);

        Assert.Equal(40, layout.GetClusters(0)[4].Width);
        Assert.Equal(80, layout.GetClusters(0)[5].X);
    }

    [Fact]
    public void Build_TabWidthOfTwo_IsTwoSpaces()
    {
        EditParagraphLayout layout = Build("\tx", NoWrap, 2, false);

        Assert.Equal(20, layout.GetClusters(0)[0].Width);
    }

    [Fact]
    public void Build_Wrapping_BreaksAfterTheLastSpaceThatFits()
    {
        EditParagraphLayout layout = Build("aaa bbb ccc", 50);

        Assert.Equal(3, layout.RowCount);
        Assert.Equal([0, 4, 8], Enumerable.Range(0, 3).Select(row => layout.GetRow(row).Start));
        Assert.Equal([4, 8, 11], Enumerable.Range(0, 3).Select(row => layout.GetRow(row).End));
        Assert.Equal(60, layout.Height);
    }

    [Fact]
    public void Build_Wrapping_LetsSpacesHangPastTheWidth()
    {
        EditParagraphLayout layout = Build("ab     c", 30);

        Assert.Equal(2, layout.RowCount);
        Assert.Equal(7, layout.GetRow(0).End);
        Assert.Equal(7, layout.GetRow(1).Start);
    }

    [Fact]
    public void Build_Wrapping_BreaksALongWordBeforeTheClusterThatOverflows()
    {
        EditParagraphLayout layout = Build("abcdefgh", 35);

        Assert.Equal(3, layout.RowCount);
        Assert.Equal(3, layout.GetRow(0).End);
        Assert.Equal(6, layout.GetRow(1).End);
        Assert.Equal(8, layout.GetRow(2).End);
    }

    [Fact]
    public void Build_Wrapping_AClusterWiderThanTheWidthStillGetsARow()
    {
        EditParagraphLayout layout = Build("ああ", 5);

        Assert.Equal(2, layout.RowCount);
    }

    [Fact]
    public void Build_Wrapping_ExactlyFittingTextStaysOnOneRow()
    {
        EditParagraphLayout layout = Build("abcde", 50);

        Assert.Equal(1, layout.RowCount);
    }

    [Fact]
    public void Build_TabsAlignedToStops_RestartTheStopsOnEachRow()
    {
        EditParagraphLayout layout = Build("aaaaaa bb\tc", 70, 4, true);

        Assert.Equal(2, layout.RowCount);
        Assert.Equal(20, layout.GetClusters(1)[2].Width);
    }

    [Fact]
    public void Build_ObjectCluster_RaisesTheRowHeight()
    {
        measurer.ObjectHeight = 50;

        EditParagraphLayout layout = Build("a￼b", NoWrap);

        Assert.Equal(50, layout.GetRow(0).Height);
        Assert.Equal(50, layout.Height);
    }

    [Fact]
    public void Build_SurrogatePair_IsOneCluster()
    {
        EditParagraphLayout layout = Build("a\U0001F600b", NoWrap);

        Assert.Equal(3, layout.GetClusters(0).Length);
        Assert.Equal(2, layout.GetClusters(0)[1].Length);
    }

    [Fact]
    public void Build_MeasurerThatDoesNotCoverTheText_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => EditLayoutBuilder.Build(new ShortMeasurer(), "abc", 0, new EditLayoutOptions(NoWrap, 4, false)));
    }

    [Fact]
    public void GetX_PositionInsideAClusterUsesItsEdge()
    {
        EditParagraphLayout layout = Build("a\U0001F600b", NoWrap);

        Assert.Equal(10, layout.GetX(0, 1));
        Assert.Equal(10, layout.GetX(0, 2));
        Assert.Equal(30, layout.GetX(0, 3));
        Assert.Equal(40, layout.GetX(0, 4));
    }

    [Theory]
    [InlineData(-3, 0)]
    [InlineData(4, 0)]
    [InlineData(6, 1)]
    [InlineData(14, 1)]
    [InlineData(16, 2)]
    [InlineData(100, 3)]
    public void HitTest_PicksTheNearestSideOfACluster(double x, int expected)
    {
        Assert.Equal(expected, Build("abc", NoWrap).HitTest(0, x).Position);
    }

    [Fact]
    public void HitTest_PastTheEndOfAWrappedRow_StaysOnThatRow()
    {
        EditParagraphLayout layout = Build("aaa bbb ccc", 50);

        EditHitResult hit = layout.HitTest(0, 500);

        Assert.Equal(4, hit.Position);
        Assert.True(hit.IsUpstream);
        Assert.False(layout.HitTest(2, 500).IsUpstream);
    }

    [Fact]
    public void FindRow_StartOfAWrappedRow_BelongsToThePreviousRowWhenUpstream()
    {
        EditParagraphLayout layout = Build("aaa bbb ccc", 50);

        Assert.Equal(1, layout.FindRow(4, false));
        Assert.Equal(0, layout.FindRow(4, true));
        Assert.Equal(2, layout.FindRow(11, false));
    }

    [Fact]
    public void FindRowAtY_ReturnsTheRowHoldingY()
    {
        EditParagraphLayout layout = Build("aaa bbb ccc", 50);

        Assert.Equal(0, layout.FindRowAtY(5));
        Assert.Equal(1, layout.FindRowAtY(25));
        Assert.Equal(2, layout.FindRowAtY(500));
    }

    private EditParagraphLayout Build(string text, double wrapWidth)
    {
        return Build(text, wrapWidth, 4, false);
    }

    private EditParagraphLayout Build(string text, double wrapWidth, int tabWidth, bool alignTabsToStops)
    {
        return EditLayoutBuilder.Build(measurer, text, 0, new EditLayoutOptions(wrapWidth, tabWidth, alignTabsToStops));
    }

    private sealed class ShortMeasurer : IEditTextMeasurer
    {
        public double SpaceWidth => 10;

        public double LineHeight => 20;

        public void MeasureClusters(string text, int start, int length, int documentOffset, List<EditTextCluster> clusters)
        {
            clusters.Add(new EditTextCluster(1, 10, false, false, 0));
        }
    }
}
