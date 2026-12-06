using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditDropThresholdTests
{
    private const double Distance = 4;

    [Theory]
    [InlineData(10.0, 10.0, 10.0, 10.0, false)]
    [InlineData(10.0, 10.0, 14.0, 10.0, false)]
    [InlineData(10.0, 10.0, 6.0, 14.0, false)]
    [InlineData(10.0, 10.0, 14.5, 10.0, true)]
    [InlineData(10.0, 10.0, 5.5, 10.0, true)]
    [InlineData(10.0, 10.0, 10.0, 14.5, true)]
    [InlineData(10.0, 10.0, 10.0, 5.5, true)]
    public void IsExceeded_ComparesEachAxisWithTheDistance(double originX, double originY, double x, double y, bool expected)
    {
        Assert.Equal(expected, EditDropThreshold.IsExceeded(originX, originY, x, y, Distance));
    }

    [Fact]
    public void IsExceeded_NegativeDistance_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EditDropThreshold.IsExceeded(0, 0, 1, 1, -1));
    }
}
