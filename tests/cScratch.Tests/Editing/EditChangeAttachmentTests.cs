using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditChangeAttachmentTests
{
    private const string Marker = "\uFFFC";

    private readonly EditTestPayload picture = EditTestPayload.Light("picture");

    [Fact]
    public void Equals_SameAttachmentsInDifferentLists_AreEqual()
    {
        EditChange left = new(1, Marker, string.Empty, [new EditAttachment(0, picture)], []);
        EditChange right = new(1, Marker, string.Empty, [new EditAttachment(0, picture)], []);

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentPayload_AreNotEqual()
    {
        EditChange left = new(1, Marker, string.Empty, [new EditAttachment(0, picture)], []);
        EditChange right = new(1, Marker, string.Empty, [new EditAttachment(0, EditTestPayload.Light("other"))], []);

        Assert.NotEqual(left, right);
    }

    [Fact]
    public void Equals_PlainChangeAndOneWithAttachment_AreNotEqual()
    {
        EditChange plain = new(1, Marker, string.Empty);
        EditChange attached = new(1, Marker, string.Empty, [new EditAttachment(0, picture)], []);

        Assert.NotEqual(plain, attached);
    }

    [Fact]
    public void Size_AddsThePayloadWeights()
    {
        EditChange change = new(0, "ab", Marker, [], [new EditAttachment(0, new EditTestPayload("heavy", 40))]);

        Assert.Equal(2 + 1 + 40, change.Size);
    }

    [Fact]
    public void TryMergeWithNext_ChangeWithAttachments_DoesNotMerge()
    {
        EditChange removal = new(1, Marker, string.Empty, [new EditAttachment(0, picture)], []);
        EditChange typed = new(1, string.Empty, "x");

        Assert.False(removal.TryMergeWithNext(typed, out EditChange? merged));
        Assert.Null(merged);
        Assert.False(typed.TryMergeWithNext(removal, out merged));
        Assert.Null(merged);
    }

    [Fact]
    public void Invert_SwapsRemovedAndInsertedAttachments()
    {
        EditAttachment attachment = new(0, picture);
        EditChange insertion = new(1, string.Empty, Marker, [], [attachment]);

        EditChange inverse = EditChangeSet.Invert([insertion]).Single();

        Assert.Equal(Marker, inverse.RemovedText);
        Assert.Same(attachment, Assert.Single(inverse.RemovedAttachments));
        Assert.Empty(inverse.InsertedAttachments);
    }

    [Fact]
    public void Apply_IgnoresAttachmentsAndWorksOnText()
    {
        EditChange insertion = new(1, string.Empty, Marker, [], [new EditAttachment(0, picture)]);

        string result = EditChangeSet.Apply("ab", [insertion]);

        Assert.Equal("a" + Marker + "b", result);
    }
}
