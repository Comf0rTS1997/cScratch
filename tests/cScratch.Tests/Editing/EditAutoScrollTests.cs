using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditAutoScrollTests
{
    private const double Band = 20;
    private const double MaxStep = 40;
    private const double Height = 400;

    [Theory]
    [InlineData(200.0, 0.0)]
    [InlineData(20.0, 0.0)]
    [InlineData(380.0, 0.0)]
    [InlineData(10.0, -20.0)]
    [InlineData(0.0, -40.0)]
    [InlineData(-300.0, -40.0)]
    [InlineData(390.0, 20.0)]
    [InlineData(400.0, 40.0)]
    [InlineData(900.0, 40.0)]
    public void GetStep_ScalesWithDepthIntoTheEdgeBands(double pointerY, double expected)
    {
        Assert.Equal(expected, EditAutoScroll.GetStep(pointerY, Height, Band, MaxStep));
    }

    [Fact]
    public void GetStep_ViewportSmallerThanBothBands_DoesNotScroll()
    {
        Assert.Equal(0, EditAutoScroll.GetStep(5, 30, Band, MaxStep));
    }

    [Fact]
    public void GetStep_NonPositiveBand_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EditAutoScroll.GetStep(5, Height, 0, MaxStep));
    }
}
