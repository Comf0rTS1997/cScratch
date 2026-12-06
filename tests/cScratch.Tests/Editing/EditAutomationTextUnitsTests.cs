using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditAutomationTextUnitsTests
{
    private const string Smiley = "\U0001F600";

    [Theory]
    [InlineData("abc", 0, 0, 1)]
    [InlineData("abc", 2, 2, 3)]
    public void ClusterAt_PlainCharacter_IsOneUnit(string text, int column, int start, int end)
    {
        Assert.Equal((start, end), EditAutomationTextUnits.ClusterAt(text, column));
    }

    [Theory]
    [InlineData(1, 1, 3)]
    [InlineData(2, 1, 3)]
    [InlineData(3, 3, 4)]
    public void ClusterAt_SurrogatePair_IsOneCluster(int column, int start, int end)
    {
        Assert.Equal((start, end), EditAutomationTextUnits.ClusterAt("a" + Smiley + "b", column));
    }

    [Fact]
    public void ClusterAt_LongSequenceBeyondTheLookBehind_StillFindsTheClusterThatHoldsTheColumn()
    {
        string text = new string('a', 200) + "é" + "b";

        Assert.Equal((200, 202), EditAutomationTextUnits.ClusterAt(text, 201));
        Assert.Equal((202, 203), EditAutomationTextUnits.ClusterAt(text, 202));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void ClusterAt_ColumnOutsideTheText_Throws(int column)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EditAutomationTextUnits.ClusterAt("abc", column));
    }

    [Theory]
    [InlineData("foo bar", 0, 0, 4)]
    [InlineData("foo bar", 3, 0, 4)]
    [InlineData("foo bar", 5, 4, 7)]
    [InlineData("foo   bar", 4, 0, 6)]
    [InlineData("foo.bar", 3, 3, 4)]
    [InlineData("  foo", 0, 0, 2)]
    [InlineData("a", 0, 0, 1)]
    public void WordAt_IsTheWordWithTheSpacesAfterIt(string text, int column, int start, int end)
    {
        Assert.Equal((start, end), EditAutomationTextUnits.WordAt(text, column));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void WordAt_ColumnOutsideTheText_Throws(int column)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EditAutomationTextUnits.WordAt("abc", column));
    }
}
