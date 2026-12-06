using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditZoomTests
{
    [Theory]
    [InlineData(0.0, 0.1)]
    [InlineData(-3.0, 0.1)]
    [InlineData(0.05, 0.1)]
    [InlineData(1.0, 1.0)]
    [InlineData(7.5, 5.0)]
    [InlineData(1.2345, 1.23)]
    public void Clamp_LimitsToTheRangeAndRoundsToTwoDecimals(double factor, double expected)
    {
        Assert.Equal(expected, EditZoom.Clamp(factor));
    }

    [Fact]
    public void Clamp_NaN_BecomesOneHundredPercent()
    {
        Assert.Equal(EditZoom.Default, EditZoom.Clamp(double.NaN));
    }

    [Theory]
    [InlineData(1.0, 1, 1.1)]
    [InlineData(1.0, -1, 0.9)]
    [InlineData(1.0, 3, 1.3)]
    [InlineData(0.1, -1, 0.1)]
    [InlineData(5.0, 1, 5.0)]
    [InlineData(1.04, 1, 1.1)]
    [InlineData(1.06, 1, 1.2)]
    [InlineData(1.0, 0, 1.0)]
    public void StepBy_MovesInTenPercentStepsFromTheNearestStep(double current, int steps, double expected)
    {
        Assert.Equal(expected, EditZoom.StepBy(current, steps));
    }

    [Fact]
    public void StepBy_ManyStepsDown_StopsAtTheMinimum()
    {
        Assert.Equal(EditZoom.Minimum, EditZoom.StepBy(1.0, -50));
    }

    [Fact]
    public void StepBy_RepeatedZoomIn_ReachesExactlyTheMaximum()
    {
        double factor = EditZoom.Default;
        for (int index = 0; index < 60; index++)
        {
            factor = EditZoom.StepBy(factor, 1);
        }

        Assert.Equal(EditZoom.Maximum, factor);
    }
}
