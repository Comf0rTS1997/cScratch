using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditChangeTests
{
    [Fact]
    public void FromDiff_CopiesOnlyTheChangedText()
    {
        EditChange change = EditChange.FromDiff("hello world", "hello there", EditTextDiff.Compute("hello world", "hello there"));

        Assert.Equal(new EditChange(6, "world", "there"), change);
    }

    [Theory]
    [InlineData("", "a", "ab")]
    [InlineData("abc", "abXc", "abXYc")]
    [InlineData("start abc", "start ab", "start a")]
    [InlineData("abc", "ab", "abX")]
    [InlineData("hello world", "hello", "hello there")]
    [InlineData("abc", "aXc", "aYXc")]
    [InlineData("abcdef", "abef", "aef")]
    public void TryMergeWithNext_TouchingChanges_EqualsDiffOfFirstAndLastText(string first, string middle, string last)
    {
        EditChange earlier = EditChange.FromDiff(first, middle, EditTextDiff.Compute(first, middle));
        EditChange later = EditChange.FromDiff(middle, last, EditTextDiff.Compute(middle, last));

        bool mergedOk = earlier.TryMergeWithNext(later, out EditChange? merged);

        Assert.True(mergedOk);
        Assert.Equal(last, EditChangeSet.Apply(first, [merged!]));
        Assert.Equal(EditChange.FromDiff(first, last, EditTextDiff.Compute(first, last)), merged);
    }

    [Fact]
    public void TryMergeWithNext_ChangesThatCancelOut_MergeIntoEmptyChange()
    {
        EditChange typed = new(3, string.Empty, "x");
        EditChange erased = new(3, "x", string.Empty);

        bool mergedOk = typed.TryMergeWithNext(erased, out EditChange? merged);

        Assert.True(mergedOk);
        Assert.True(merged!.IsEmpty);
    }

    [Fact]
    public void TryMergeWithNext_DisjointChanges_DoNotMerge()
    {
        EditChange early = new(0, string.Empty, "a");
        EditChange late = new(5, "x", "y");

        bool mergedOk = early.TryMergeWithNext(late, out EditChange? merged);

        Assert.False(mergedOk);
        Assert.Null(merged);
    }

    [Fact]
    public void Size_CountsRemovedAndInsertedText()
    {
        EditChange change = new(4, "abc", "de");

        Assert.Equal(5, change.Size);
        Assert.Equal(-1, change.Delta);
        Assert.Equal(7, change.RemovedEnd);
        Assert.Equal(6, change.InsertedEnd);
    }
}
