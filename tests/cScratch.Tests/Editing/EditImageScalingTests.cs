using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditImageScalingTests
{
    [Fact]
    public void FitWithin_ImageThatFits_IsNotEnlarged()
    {
        EditImageSize size = EditImageScaling.FitWithin(200, 100, 800, 480);

        Assert.Equal(new EditImageSize(200, 100), size);
    }

    [Fact]
    public void FitWithin_TooWide_ShrinksToTheWidthKeepingTheRatio()
    {
        EditImageSize size = EditImageScaling.FitWithin(1600, 400, 800, 480);

        Assert.Equal(new EditImageSize(800, 200), size);
    }

    [Fact]
    public void FitWithin_TooTall_ShrinksToTheHeightKeepingTheRatio()
    {
        EditImageSize size = EditImageScaling.FitWithin(600, 1920, 800, 480);

        Assert.Equal(new EditImageSize(150, 480), size);
    }

    [Fact]
    public void FitWithin_TooBigInBothDirections_UsesTheTighterLimit()
    {
        EditImageSize size = EditImageScaling.FitWithin(4000, 3000, 800, 480);

        Assert.Equal(new EditImageSize(640, 480), size);
    }

    [Fact]
    public void FitWithin_ExtremeAspectRatio_KeepsAtLeastOnePixel()
    {
        EditImageSize size = EditImageScaling.FitWithin(10_000, 2, 100, 100);

        Assert.Equal(new EditImageSize(100, 1), size);
    }

    [Theory]
    [InlineData(0, 10, 10, 10)]
    [InlineData(10, 0, 10, 10)]
    [InlineData(10, 10, 0, 10)]
    [InlineData(10, 10, 10, -1)]
    public void FitWithin_NonPositiveArguments_Throw(int width, int height, int maxWidth, int maxHeight)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EditImageScaling.FitWithin(width, height, maxWidth, maxHeight));
    }
}
