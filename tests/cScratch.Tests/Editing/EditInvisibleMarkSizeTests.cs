using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditInvisibleMarkSizeTests
{
    private const double Diameter = 2.2;

    [Fact]
    public void Fit_CellWiderThanTheMark_KeepsTheNominalDiameter()
    {
        Assert.Equal(Diameter, EditInvisibleMarkSize.Fit(Diameter, 8));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(1)]
    [InlineData(0.25)]
    public void Fit_CellNarrowerThanTheMark_ShrinksTheMarkToTheCell(double cellWidth)
    {
        Assert.Equal(cellWidth, EditInvisibleMarkSize.Fit(Diameter, cellWidth));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Fit_CellWithoutUsableWidth_GivesNoMark(double cellWidth)
    {
        Assert.Equal(0, EditInvisibleMarkSize.Fit(Diameter, cellWidth));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(-1)]
    public void Fit_UnusableNominalDiameter_GivesNoMark(double nominal)
    {
        Assert.Equal(0, EditInvisibleMarkSize.Fit(nominal, 8));
    }
}
