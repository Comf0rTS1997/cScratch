using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditTextDiffTests
{
    [Theory]
    [InlineData("abc", "abc", 3, 0, 0)]
    [InlineData("abc", "aXbc", 1, 0, 1)]
    [InlineData("abc", "ac", 1, 1, 0)]
    [InlineData("abc", "xyz", 0, 3, 3)]
    [InlineData("hello world", "hello there", 6, 5, 5)]
    [InlineData("", "new", 0, 0, 3)]
    [InlineData("old", "", 0, 3, 0)]
    [InlineData("aaa", "aaaa", 3, 0, 1)]
    [InlineData("abab", "ab", 2, 2, 0)]
    public void Compute_FindsMinimalChange(string oldText, string newText, int start, int oldLength, int newLength)
    {
        EditTextChange change = EditTextDiff.Compute(oldText, newText);

        Assert.Equal(new EditTextChange(start, oldLength, newLength), change);
    }

    [Fact]
    public void Compute_Segment_ReportsStartRelativeToSegment()
    {
        EditTextChange change = EditTextDiff.Compute("xxabcxx".AsSpan(2, 3), "aXc".AsSpan());

        Assert.Equal(new EditTextChange(1, 1, 1), change);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(255)]
    [InlineData(256)]
    [InlineData(257)]
    [InlineData(5_000)]
    public void Compute_ChangeFarFromEnd_FindsSuffixAcrossBlocks(int suffixLength)
    {
        string tail = string.Concat(Enumerable.Range(0, suffixLength).Select(index => (char)('a' + (index % 26))));

        EditTextChange change = EditTextDiff.Compute("head" + tail, "HEAD" + tail);

        Assert.Equal(new EditTextChange(0, 4, 4), change);
    }

    [Theory]
    [InlineData("aaa", "aaaa", 1, 1)]
    [InlineData("aaa", "aaaa", 3, 3)]
    [InlineData("aaa", "aa", 2, 2)]
    [InlineData("aaaa", "aa", 1, 1)]
    [InlineData("abc", "abXc", 0, 2)]
    public void ComputeAt_AmbiguousChange_PrefersAlignmentTouchingAnchor(string oldText, string newText, int caret, int expectedStart)
    {
        EditTextChange change = EditTextDiff.ComputeAt(oldText, newText, EditSelection.Caret(caret));

        Assert.Equal(expectedStart, change.Start);
        Assert.Equal(EditTextDiff.Compute(oldText, newText) with { Start = expectedStart }, change);
    }

    [Theory]
    [InlineData(2, 0, 2, 0, true)]
    [InlineData(2, 1, 0, 3, true)]
    [InlineData(2, 1, 4, 0, false)]
    [InlineData(5, 0, 1, 3, false)]
    public void Touches_ChecksRemovedRangeAgainstSelection(int start, int oldLength, int selectionStart, int selectionLength, bool expected)
    {
        bool touches = EditTextDiff.Touches(new EditTextChange(start, oldLength, 1), new EditSelection(selectionStart, selectionLength));

        Assert.Equal(expected, touches);
    }

    [Fact]
    public void Compute_IdenticalTexts_IsEmpty()
    {
        EditTextChange change = EditTextDiff.Compute("same", "same");

        Assert.True(change.IsEmpty);
    }

    [Theory]
    [InlineData("ab", "abc", 2, 0)]
    [InlineData("abc", "ab", 3, 0)]
    [InlineData("abc", "ac", 1, 0)]
    [InlineData("aaa", "aaaa", 1, 0)]
    [InlineData("aaa", "aa", 1, 0)]
    [InlineData("hello world", "hello there", 6, 5)]
    [InlineData("", "a", 0, 0)]
    public void IsChangeAtSelection_EditAtSelection_IsTrue(string oldText, string newText, int selectionStart, int selectionLength)
    {
        bool isAtSelection = EditTextDiff.IsChangeAtSelection(oldText, newText, new EditSelection(selectionStart, selectionLength));

        Assert.True(isAtSelection);
    }

    [Theory]
    [InlineData("abc", "Xabc", 3, 0)]
    [InlineData("abc", "abXc", 0, 0)]
    [InlineData("abcabc", "abcXabc", 6, 0)]
    [InlineData("hello world", "hello there", 0, 5)]
    [InlineData("abcdef", "abef", 6, 0)]
    public void IsChangeAtSelection_EditElsewhere_IsFalse(string oldText, string newText, int selectionStart, int selectionLength)
    {
        bool isAtSelection = EditTextDiff.IsChangeAtSelection(oldText, newText, new EditSelection(selectionStart, selectionLength));

        Assert.False(isAtSelection);
    }
}
