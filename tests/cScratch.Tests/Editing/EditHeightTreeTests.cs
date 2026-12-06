using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditHeightTreeTests
{
    [Fact]
    public void GetTop_SumsThePrecedingHeights()
    {
        EditHeightTree tree = Create(20, 40, 20, 60);

        Assert.Equal(0, tree.GetTop(0));
        Assert.Equal(20, tree.GetTop(1));
        Assert.Equal(60, tree.GetTop(2));
        Assert.Equal(80, tree.GetTop(3));
        Assert.Equal(140, tree.Total);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(19.9, 0)]
    [InlineData(20, 1)]
    [InlineData(59.9, 1)]
    [InlineData(60, 2)]
    [InlineData(139, 3)]
    [InlineData(500, 3)]
    public void FindIndex_ReturnsTheParagraphHoldingY(double y, int expected)
    {
        Assert.Equal(expected, Create(20, 40, 20, 60).FindIndex(y));
    }

    [Fact]
    public void SetHeight_UpdatesLaterTopsAndTheTotal()
    {
        EditHeightTree tree = Create(20, 20, 20);

        tree.SetHeight(0, 50);

        Assert.Equal(50, tree.GetTop(1));
        Assert.Equal(90, tree.Total);
        Assert.Equal(1, tree.FindIndex(50));
    }

    [Fact]
    public void Splice_ReplacesAndInsertsHeights()
    {
        EditHeightTree tree = Create(10, 20, 30);

        tree.Splice(1, 1, [5, 5, 5]);

        Assert.Equal(5, tree.Count);
        Assert.Equal(55, tree.Total);
        Assert.Equal(20, tree.GetTop(3));
    }

    [Fact]
    public void FindIndex_MatchesALinearScanOnRandomHeights()
    {
        Random random = new(5);
        double[] heights = Enumerable.Range(0, 1000).Select(_ => 1 + random.Next(100) / 4.0).ToArray();
        EditHeightTree tree = new();
        tree.Rebuild(heights);

        for (int step = 0; step < 500; step++)
        {
            double y = random.NextDouble() * tree.Total;
            double top = 0;
            int expected = 0;
            while (expected < heights.Length - 1 && top + heights[expected] <= y)
            {
                top += heights[expected];
                expected++;
            }

            Assert.Equal(expected, tree.FindIndex(y));
        }
    }

    [Fact]
    public void FindIndex_EmptyTree_ReturnsZero()
    {
        Assert.Equal(0, new EditHeightTree().FindIndex(10));
    }

    private static EditHeightTree Create(params double[] heights)
    {
        EditHeightTree tree = new();
        tree.Rebuild(heights);
        return tree;
    }
}
