using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditTextWindowTests
{
    [Fact]
    public void Contains_ComparesBothEnds()
    {
        EditTextWindow outer = new(10, 50);

        Assert.True(outer.Contains(new EditTextWindow(10, 50)));
        Assert.True(outer.Contains(new EditTextWindow(20, 30)));
        Assert.False(outer.Contains(new EditTextWindow(5, 30)));
        Assert.False(outer.Contains(new EditTextWindow(20, 51)));
    }
}
