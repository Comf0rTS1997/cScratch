using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditAutomationLayoutRowsTests
{
    [Fact]
    public void GetRowBounds_PositionAtTheStartOfAWrappedRow_BelongsToThatRow()
    {
        EditAutomationDriver driver = new("aaa bbb ccc\nxy", EditAutomationDriver.WrapFiveCells);

        Assert.Equal(new EditRowBounds(4, 8, false), driver.Rows.GetRowBounds(4));
        Assert.Equal(new EditRowBounds(8, 11, true), driver.Rows.GetRowBounds(11));
        Assert.Equal(new EditRowBounds(12, 14, true), driver.Rows.GetRowBounds(14));
    }

    [Fact]
    public void Constructor_NullMap_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new EditAutomationLayoutRows(null!));
    }
}
