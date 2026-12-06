using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditImageDisplayTests
{
    private const int TabWidth = 4;

    [Fact]
    public void GetMaxSize_WithoutWrapping_UsesTheFixedCaps()
    {
        EditImageSize max = EditImageDisplay.GetMaxSize(CreateOptions(0));

        Assert.Equal(new EditImageSize(EditImageDisplay.MaxWidth, EditImageDisplay.MaxHeight), max);
    }

    [Fact]
    public void GetMaxSize_Wrapping_UsesTheWholeNumberOfTheWrapWidth()
    {
        EditImageSize max = EditImageDisplay.GetMaxSize(CreateOptions(700.9));

        Assert.Equal(new EditImageSize(700, EditImageDisplay.MaxHeight), max);
    }

    [Fact]
    public void GetMaxSize_VeryNarrowWrapWidth_KeepsTheMinimumWidth()
    {
        EditImageSize max = EditImageDisplay.GetMaxSize(CreateOptions(20));

        Assert.Equal(EditImageDisplay.MinWidth, max.Width);
    }

    [Fact]
    public void GetMaxSize_WrapWidthAboveTheCap_UsesTheCap()
    {
        EditImageSize max = EditImageDisplay.GetMaxSize(CreateOptions(10_000));

        Assert.Equal(EditImageDisplay.MaxWidth, max.Width);
    }

    [Fact]
    public void GetDisplaySize_ImageWiderThanTheRow_FitsTheWrapWidth()
    {
        EditImageSize size = EditImageDisplay.GetDisplaySize(2000, 1000, CreateOptions(800));

        Assert.Equal(new EditImageSize(800, 400), size);
    }

    [Fact]
    public void GetDisplaySize_TallImage_IsLimitedByTheHeight()
    {
        EditImageSize size = EditImageDisplay.GetDisplaySize(600, 1920, CreateOptions(800));

        Assert.Equal(new EditImageSize(150, EditImageDisplay.MaxHeight), size);
    }

    [Fact]
    public void GetDisplaySize_SmallImage_IsNotEnlarged()
    {
        EditImageSize size = EditImageDisplay.GetDisplaySize(120, 80, CreateOptions(800));

        Assert.Equal(new EditImageSize(120, 80), size);
    }

    [Fact]
    public void GetDisplaySize_WiderWindow_ShowsTheSameImageLarger()
    {
        EditImageSize narrow = EditImageDisplay.GetDisplaySize(1600, 400, CreateOptions(400));
        EditImageSize wide = EditImageDisplay.GetDisplaySize(1600, 400, CreateOptions(1200));

        Assert.Equal(new EditImageSize(400, 100), narrow);
        Assert.Equal(new EditImageSize(1200, 300), wide);
    }

    [Fact]
    public void GetDecodeSize_ScalesTheLimitsByTheRasterizationScale()
    {
        EditImageSize size = EditImageDisplay.GetDecodeSize(10_000, 10_000, 2.0);

        Assert.Equal(new EditImageSize(2 * EditImageDisplay.MaxHeight, 2 * EditImageDisplay.MaxHeight), size);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void GetDecodeSize_ScaleBelowOneOrNotFinite_UsesTheUnscaledLimits(double scale)
    {
        EditImageSize size = EditImageDisplay.GetDecodeSize(10_000, 10_000, scale);

        Assert.Equal(new EditImageSize(EditImageDisplay.MaxHeight, EditImageDisplay.MaxHeight), size);
    }

    [Fact]
    public void GetDecodeSize_SmallImage_IsNotEnlarged()
    {
        EditImageSize size = EditImageDisplay.GetDecodeSize(100, 50, 2.0);

        Assert.Equal(new EditImageSize(100, 50), size);
    }

    private static EditLayoutOptions CreateOptions(double wrapWidth)
    {
        return new EditLayoutOptions(wrapWidth, TabWidth, false);
    }
}
