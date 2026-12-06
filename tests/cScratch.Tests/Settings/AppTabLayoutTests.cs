using cScratch.Core.Settings;

namespace cScratch.Tests.Settings;

public sealed class AppTabLayoutTests
{
    [Fact]
    public void Default_IsFixedWidthTabsOfFourSpaces()
    {
        Assert.Equal(4, AppTabLayout.Default.Width);
        Assert.False(AppTabLayout.Default.AlignToStops);
        Assert.Equal(AppTabLayout.DefaultWidth, AppTabLayout.Default.Width);
    }

    [Fact]
    public void Range_ContainsTheDefault()
    {
        Assert.InRange(AppTabLayout.DefaultWidth, AppTabLayout.MinWidth, AppTabLayout.MaxWidth);
        Assert.Equal(1, AppTabLayout.MinWidth);
        Assert.Equal(16, AppTabLayout.MaxWidth);
    }

    [Theory]
    [InlineData(4, 4)]
    [InlineData(1, 1)]
    [InlineData(16, 16)]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    [InlineData(17, 16)]
    [InlineData(1000, 16)]
    [InlineData(2.4, 2)]
    [InlineData(2.5, 3)]
    [InlineData(15.6, 16)]
    [InlineData(0.2, 1)]
    [InlineData(double.PositiveInfinity, 16)]
    [InlineData(double.NegativeInfinity, 1)]
    public void ClampWidth_LimitsToTheRangeAndRoundsToWholeSpaces(double width, int expected)
    {
        Assert.Equal(expected, AppTabLayout.ClampWidth(width));
    }

    [Fact]
    public void ClampWidth_NotANumber_BecomesTheDefault()
    {
        Assert.Equal(AppTabLayout.DefaultWidth, AppTabLayout.ClampWidth(double.NaN));
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(2, false)]
    public void Create_KeepsAValidChoice(int width, bool alignToStops)
    {
        AppTabLayout layout = AppTabLayout.Create(width, alignToStops);

        Assert.Equal(width, layout.Width);
        Assert.Equal(alignToStops, layout.AlignToStops);
    }

    [Fact]
    public void Create_OutOfRangeWidth_IsClamped()
    {
        Assert.Equal(AppTabLayout.MaxWidth, AppTabLayout.Create(99, false).Width);
        Assert.Equal(AppTabLayout.MinWidth, AppTabLayout.Create(-1, true).Width);
    }

    [Fact]
    public void Equality_ComparesTheChoice()
    {
        Assert.Equal(AppTabLayout.Create(4, false), AppTabLayout.Default);
        Assert.NotEqual(AppTabLayout.Create(4, true), AppTabLayout.Default);
        Assert.NotEqual(AppTabLayout.Create(5, false), AppTabLayout.Default);
    }
}
