using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditInvisibleTabArrowTests
{
    private const double Margin = 3;
    private const double HeadWidth = 3;
    private const double Tolerance = 1e-9;

    [Fact]
    public void Fit_WideCell_RunsFromMarginToMarginWithTheHeadAtTheEnd()
    {
        EditInvisibleTabArrow arrow = EditInvisibleTabArrow.Fit(40, Margin, HeadWidth);

        Assert.Equal(new EditInvisibleTabArrow(3, 34, 34, 3), arrow);
        Assert.False(arrow.IsEmpty);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(11.9)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(25)]
    [InlineData(64)]
    public void Fit_AnyCellWidth_KeepsEveryPartInsideTheCell(double cellWidth)
    {
        EditInvisibleTabArrow arrow = EditInvisibleTabArrow.Fit(cellWidth, Margin, HeadWidth);

        Assert.False(arrow.IsEmpty);
        Assert.True(arrow.LineStart >= 0);
        Assert.True(arrow.LineStart + arrow.LineLength <= cellWidth + Tolerance);
        Assert.True(arrow.HeadStart >= arrow.LineStart - Tolerance);
        Assert.True(arrow.HeadStart + arrow.HeadWidth <= cellWidth + Tolerance);
        Assert.True(arrow.HeadWidth <= HeadWidth + Tolerance);
    }

    [Fact]
    public void Fit_CellNarrowerThanTheHead_ShrinksTheHeadInsideTheCell()
    {
        EditInvisibleTabArrow arrow = EditInvisibleTabArrow.Fit(4, Margin, HeadWidth);

        Assert.Equal(1, arrow.LineStart, Tolerance);
        Assert.Equal(2, arrow.LineLength, Tolerance);
        Assert.Equal(2, arrow.HeadWidth, Tolerance);
        Assert.Equal(arrow.LineStart, arrow.HeadStart, Tolerance);
    }

    [Fact]
    public void Fit_ShrinkingCell_NeverMovesTheArrowEndPastTheCellEnd()
    {
        for (double width = 40; width > 0; width -= 0.5)
        {
            EditInvisibleTabArrow arrow = EditInvisibleTabArrow.Fit(width, Margin, HeadWidth);

            Assert.True(arrow.HeadStart + arrow.HeadWidth <= width + Tolerance, $"The head of a {width} wide cell ends at {arrow.HeadStart + arrow.HeadWidth}.");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Fit_CellWithoutUsableWidth_HasNoArrow(double cellWidth)
    {
        Assert.True(EditInvisibleTabArrow.Fit(cellWidth, Margin, HeadWidth).IsEmpty);
    }

    [Fact]
    public void Fit_NegativeMarginAndHead_AreTreatedAsZero()
    {
        EditInvisibleTabArrow arrow = EditInvisibleTabArrow.Fit(10, -2, -1);

        Assert.Equal(new EditInvisibleTabArrow(0, 10, 10, 0), arrow);
    }
}
