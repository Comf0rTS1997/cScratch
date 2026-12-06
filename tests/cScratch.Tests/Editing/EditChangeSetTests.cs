using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditChangeSetTests
{
    [Fact]
    public void Apply_SeveralChanges_UsesOffsetsOfOriginalText()
    {
        EditChange[] changes = [new EditChange(0, "a", "AA"), new EditChange(2, "c", string.Empty), new EditChange(4, string.Empty, "!")];

        string result = EditChangeSet.Apply("abcd", changes);

        Assert.Equal("AAbd!", result);
    }

    [Fact]
    public void Apply_NoChanges_ReturnsEqualText()
    {
        string result = EditChangeSet.Apply("same", []);

        Assert.Equal("same", result);
    }

    [Fact]
    public void Apply_RemovedTextMismatch_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => EditChangeSet.Apply("abcd", [new EditChange(1, "x", "y")]));
    }

    [Fact]
    public void Apply_DescendingChanges_Throws()
    {
        EditChange[] changes = [new EditChange(2, "c", "C"), new EditChange(0, "a", "A")];

        Assert.Throws<InvalidOperationException>(() => EditChangeSet.Apply("abcd", changes));
    }

    [Fact]
    public void Apply_ChangeBeyondText_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => EditChangeSet.Apply("ab", [new EditChange(1, "bc", string.Empty)]));
    }

    [Fact]
    public void Invert_ThenApply_RestoresOriginal()
    {
        const string original = "one two three four";
        EditChange[] changes = [new EditChange(0, "one", "1"), new EditChange(8, "three", "THREE!!"), new EditChange(18, string.Empty, ".")];
        string edited = EditChangeSet.Apply(original, changes);

        string restored = EditChangeSet.Apply(edited, EditChangeSet.Invert(changes));

        Assert.Equal("1 two THREE!! four.", edited);
        Assert.Equal(original, restored);
    }

    [Fact]
    public void Diff_IdenticalTexts_IsEmpty()
    {
        Assert.Empty(EditChangeSet.Diff("same", "same"));
    }

    [Fact]
    public void Narrow_ReplacementSharingEnds_KeepsOnlyTheDifference()
    {
        IReadOnlyList<EditChange> changes = EditChangeSet.Narrow("say hello world now", 4, 11, "hello there");

        Assert.Equal([new EditChange(10, "world", "there")], changes);
    }

    [Fact]
    public void Narrow_IdenticalReplacement_IsEmpty()
    {
        Assert.Empty(EditChangeSet.Narrow("abc", 1, 1, "b"));
    }

    [Fact]
    public void FromReplacements_NarrowsEachAndSkipsNoOps()
    {
        const string text = "one two three";

        IReadOnlyList<EditChange> changes = EditChangeSet.FromReplacements(text, [(0, 3, "ONE"), (4, 3, "two"), (8, 5, "threes")]);

        Assert.Equal([new EditChange(0, "one", "ONE"), new EditChange(13, string.Empty, "s")], changes);
        Assert.Equal("ONE two threes", EditChangeSet.Apply(text, changes));
    }

    [Fact]
    public void Diff_DifferentTexts_IsSingleMinimalChange()
    {
        IReadOnlyList<EditChange> changes = EditChangeSet.Diff("hello world", "hello there");

        Assert.Equal([new EditChange(6, "world", "there")], changes);
    }
}
