using cScratch.Core.Editing;
using cScratch.Core.Scripting;

namespace cScratch.Tests.Editing;

public sealed class TextFindWindowTests
{
    private static readonly ScriptTextSpan[] matches =
    [
        new(2, 3),
        new(10, 2),
        new(20, 5),
        new(30, 1),
    ];

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 0)]
    [InlineData(4, 0)]
    [InlineData(5, 1)]
    [InlineData(11, 1)]
    [InlineData(12, 2)]
    [InlineData(25, 3)]
    [InlineData(31, 4)]
    public void FirstEndingAfter_ReturnsTheFirstMatchReachingPastThePosition(int position, int expected)
    {
        Assert.Equal(expected, TextFindWindow.FirstEndingAfter(matches, position));
    }

    [Fact]
    public void Locate_ReturnsTheMatchesIntersectingTheWindow()
    {
        (int first, int count) = TextFindWindow.Locate(matches, 4, 21, 100);

        Assert.Equal(0, first);
        Assert.Equal(3, count);
    }

    [Fact]
    public void Locate_MatchTouchingOnlyTheWindowEnd_IsNotIncluded()
    {
        (int first, int count) = TextFindWindow.Locate(matches, 12, 20, 100);

        Assert.Equal(0, count);
        Assert.Equal(2, first);
    }

    [Fact]
    public void Locate_LimitsTheCount()
    {
        (int first, int count) = TextFindWindow.Locate(matches, 0, 100, 2);

        Assert.Equal(0, first);
        Assert.Equal(2, count);
    }

    [Fact]
    public void Locate_NoMatches_IsEmpty()
    {
        (int first, int count) = TextFindWindow.Locate([], 0, 100, 10);

        Assert.Equal(0, first);
        Assert.Equal(0, count);
    }
}
