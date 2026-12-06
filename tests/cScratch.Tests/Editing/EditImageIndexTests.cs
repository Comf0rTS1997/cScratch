using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditImageIndexTests
{
    private const string Marker = "￼";

    private readonly EditTestPayload first = EditTestPayload.Light("first");
    private readonly EditTestPayload second = EditTestPayload.Light("second");
    private readonly EditTestPayload third = EditTestPayload.Light("third");

    [Fact]
    public void Bind_NoObjectsAndNoMarkers_ReturnsTheSameChanges()
    {
        EditImageIndex index = new();
        IReadOnlyList<EditChange> changes = [new EditChange(0, "a", "b")];

        IReadOnlyList<EditChange> bound = index.Bind(changes);

        Assert.Same(changes, bound);
    }

    [Fact]
    public void Commit_InsertedMarker_IsTrackedAtItsPosition()
    {
        EditImageIndex index = new();

        Insert(index, "ab", 1, first);

        Assert.Equal(1, index.Count);
        Assert.Equal(1, index.GetPosition(0));
        Assert.Same(first, index.GetPayload(0));
    }

    [Fact]
    public void Commit_TextBeforeAMarker_MovesItRight()
    {
        EditImageIndex index = new();
        string text = Insert(index, "ab", 1, first);

        Apply(index, text, new EditChange(0, string.Empty, "xyz"));

        Assert.Equal(4, index.GetPosition(0));
        Assert.Same(first, index.GetPayload(0));
    }

    [Fact]
    public void Commit_TextAfterAMarker_KeepsItsPosition()
    {
        EditImageIndex index = new();
        string text = Insert(index, "ab", 1, first);

        Apply(index, text, new EditChange(2, string.Empty, "xyz"));

        Assert.Equal(1, index.GetPosition(0));
    }

    [Fact]
    public void Commit_InsertionAtTheMarker_PushesTheMarkerAfterTheText()
    {
        EditImageIndex index = new();
        string text = Insert(index, "ab", 1, first);

        Apply(index, text, new EditChange(1, string.Empty, "xy"));

        Assert.Equal(3, index.GetPosition(0));
    }

    [Fact]
    public void Commit_TextBeforeAMarkerShrinks_MovesItLeft()
    {
        EditImageIndex index = new();
        string text = Insert(index, "abcd", 3, first);

        Apply(index, text, new EditChange(0, "abc", string.Empty));

        Assert.Equal(0, index.GetPosition(0));
    }

    [Fact]
    public void Commit_RemovedMarker_DropsOnlyThatMarker()
    {
        EditImageIndex index = new();
        string text = Insert(index, Insert(index, "xy", 1, first), 3, second);

        Apply(index, text, new EditChange(1, Marker, string.Empty));

        Assert.Equal(1, index.Count);
        Assert.Equal(2, index.GetPosition(0));
        Assert.Same(second, index.GetPayload(0));
    }

    [Fact]
    public void Commit_SeveralChanges_MoveEachMarkerByTheChangesBeforeIt()
    {
        EditImageIndex index = new();
        string text = Insert(index, Insert(index, Insert(index, "abcdef", 1, first), 4, second), 7, third);
        IReadOnlyList<EditChange> changes = [new EditChange(0, string.Empty, "12"), new EditChange(2, "bc", "Z"), new EditChange(4, Marker, "!!!")];

        Apply(index, text, changes);

        Assert.Equal(2, index.Count);
        Assert.Equal(3, index.GetPosition(0));
        Assert.Same(first, index.GetPayload(0));
        Assert.Equal(10, index.GetPosition(1));
        Assert.Same(third, index.GetPayload(1));
    }

    [Fact]
    public void Commit_ChangeThatHidesARemovedMarker_ThrowsAndKeepsTheIndex()
    {
        EditImageIndex index = new();
        Insert(index, "abc", 1, first);

        Assert.Throws<InvalidOperationException>(() => index.Commit([new EditChange(0, "ab", "x")]));

        Assert.Equal(1, index.Count);
        Assert.Equal(1, index.GetPosition(0));
    }

    [Fact]
    public void Commit_ChangeThatRemovesMoreMarkersThanTracked_ThrowsAndKeepsTheIndex()
    {
        EditImageIndex index = new();
        Insert(index, "abc", 1, first);

        Assert.Throws<InvalidOperationException>(() => index.Commit([new EditChange(0, Marker + "ab" + Marker, string.Empty)]));

        Assert.Equal(1, index.Count);
        Assert.Equal(1, index.GetPosition(0));
    }

    [Fact]
    public void Bind_RemovedMarker_AttachesThePayloadOfThatMarker()
    {
        EditImageIndex index = new();
        Insert(index, Insert(index, "ab", 1, first), 3, second);

        EditChange bound = index.Bind([new EditChange(3, Marker, string.Empty)])[0];

        EditAttachment attachment = Assert.Single(bound.RemovedAttachments);
        Assert.Equal(0, attachment.Index);
        Assert.Same(second, attachment.Payload);
    }

    [Fact]
    public void Bind_SeveralMarkersInOneChange_KeepTheirIndexInsideTheRemovedText()
    {
        EditImageIndex index = new();
        Insert(index, Insert(index, "abcd", 1, first), 3, second);

        EditChange bound = index.Bind([new EditChange(0, "a" + Marker + "b" + Marker + "c", string.Empty)])[0];

        Assert.Equal(2, bound.RemovedAttachments.Count);
        Assert.Equal(1, bound.RemovedAttachments[0].Index);
        Assert.Same(first, bound.RemovedAttachments[0].Payload);
        Assert.Equal(3, bound.RemovedAttachments[1].Index);
        Assert.Same(second, bound.RemovedAttachments[1].Payload);
    }

    [Fact]
    public void Bind_InsertedMarkerWithoutAttachment_TakesTheRemovedPayloadInTheSamePlace()
    {
        EditImageIndex index = new();
        Insert(index, "ab", 1, first);

        EditChange bound = index.Bind([new EditChange(0, "a" + Marker, Marker + "A")])[0];

        EditAttachment inserted = Assert.Single(bound.InsertedAttachments);
        Assert.Equal(0, inserted.Index);
        Assert.Same(first, inserted.Payload);
    }

    [Fact]
    public void Bind_ChangeThatRemovesAnUntrackedMarker_Throws()
    {
        EditImageIndex index = new();

        Assert.Throws<InvalidOperationException>(() => index.Bind([new EditChange(1, Marker, string.Empty)]));
    }

    [Fact]
    public void CountBefore_ReturnsTheMarkersBeforeAPosition()
    {
        EditImageIndex index = new();
        Insert(index, Insert(index, "abcd", 1, first), 3, second);

        Assert.Equal(0, index.CountBefore(1));
        Assert.Equal(1, index.CountBefore(2));
        Assert.Equal(1, index.CountBefore(3));
        Assert.Equal(2, index.CountBefore(4));
        Assert.Equal(2, index.CountBefore(100));
    }

    [Fact]
    public void FindOrdinal_ReturnsTheOrdinalOfAMarkerOrMinusOne()
    {
        EditImageIndex index = new();
        Insert(index, Insert(index, "abcd", 1, first), 3, second);

        Assert.Equal(0, index.FindOrdinal(1));
        Assert.Equal(1, index.FindOrdinal(3));
        Assert.Equal(-1, index.FindOrdinal(2));
    }

    [Fact]
    public void Rebuild_TracksEveryMarkerOfTheTextAsUnknown()
    {
        EditImageIndex index = new();
        Insert(index, "ab", 1, first);

        index.Rebuild(Marker + "x" + Marker);

        Assert.Equal(2, index.Count);
        Assert.Equal(0, index.GetPosition(0));
        Assert.Equal(2, index.GetPosition(1));
        Assert.Null(index.GetPayload(0));
        Assert.Null(index.GetPayload(1));
    }

    [Fact]
    public void Commit_TypingBeforeManyMarkers_MovesAllOfThem()
    {
        const int MarkerCount = 50_000;
        EditImageIndex index = new();
        index.Rebuild(string.Concat(Enumerable.Repeat("a" + Marker, MarkerCount)));

        index.Commit([new EditChange(0, string.Empty, "xyz")]);

        Assert.Equal(MarkerCount, index.Count);
        Assert.Equal(4, index.GetPosition(0));
        Assert.Equal(2 * MarkerCount + 2, index.GetPosition(MarkerCount - 1));
    }

    [Fact]
    public void Commit_RandomEdits_KeepEveryMarkerPositionInStepWithTheText()
    {
        Random random = new(20260101);
        EditImageIndex index = new();
        string text = "start text";
        int created = 0;
        for (int step = 0; step < 400; step++)
        {
            IReadOnlyList<EditChange> changes = CreateRandomChanges(random, text, ref created);
            IReadOnlyList<EditChange> bound = index.Bind(changes);
            index.Commit(bound);
            text = EditChangeSet.Apply(text, bound);
            AssertMarkersMatchText(text, index);
        }
    }

    [Fact]
    public void Document_UndoOfADeletedImage_BringsItsPayloadBack()
    {
        EditImageIndex index = new();
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, new EditTestTimeProvider()));
        document.Binder = new EditImageBinder(index);
        document.ApplyProgrammatic([new EditChange(0, string.Empty, "ab")], EditSelection.Caret(2));
        document.ApplyProgrammatic([new EditChange(1, string.Empty, Marker, [], [new EditAttachment(0, first)])], EditSelection.Caret(2));

        document.RecordTyped(new EditChange(1, Marker, string.Empty), EditSelection.Caret(1));

        Assert.Equal(0, index.Count);
        document.Undo();
        Assert.Equal(1, index.Count);
        Assert.Equal(1, index.GetPosition(0));
        Assert.Same(first, index.GetPayload(0));
        document.Redo();
        Assert.Equal(0, index.Count);
        document.Undo();
        document.Undo();
        Assert.Equal(0, index.Count);
        document.Redo();
        Assert.Same(first, index.GetPayload(0));
    }

    [Fact]
    public void Document_ImageInsertedOverASelectionWithAnImage_UndoBringsTheOldImageBack()
    {
        EditImageIndex index = new();
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, new EditTestTimeProvider()));
        document.Binder = new EditImageBinder(index);
        document.ApplyProgrammatic([new EditChange(0, string.Empty, "a" + Marker + "b", [], [new EditAttachment(1, first)])], EditSelection.Caret(3));

        document.ApplyProgrammatic([new EditChange(0, "a" + Marker + "b", Marker + Marker, [], [new EditAttachment(0, second), new EditAttachment(1, third)])], EditSelection.Caret(2));

        Assert.Equal(2, index.Count);
        Assert.Same(second, index.GetPayload(0));
        Assert.Same(third, index.GetPayload(1));
        document.Undo();
        Assert.Equal(1, index.Count);
        Assert.Equal(1, index.GetPosition(0));
        Assert.Same(first, index.GetPayload(0));
        document.Redo();
        Assert.Equal(2, index.Count);
        Assert.Same(second, index.GetPayload(0));
        Assert.Same(third, index.GetPayload(1));
    }

    [Fact]
    public void Document_TypingBeforeAnImage_KeepsItsPositionCurrent()
    {
        EditImageIndex index = new();
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, new EditTestTimeProvider()));
        document.Binder = new EditImageBinder(index);
        document.ApplyProgrammatic([new EditChange(0, string.Empty, Marker, [], [new EditAttachment(0, first)])], EditSelection.Caret(1));

        document.RecordTyped(new EditChange(0, string.Empty, "x"), EditSelection.Caret(1));
        document.RecordTyped(new EditChange(1, string.Empty, "y"), EditSelection.Caret(2));

        Assert.Equal('￼', document.CharAt(index.GetPosition(0)));
        Assert.Equal(2, index.GetPosition(0));
    }

    private static string Insert(EditImageIndex index, string text, int offset, EditTestPayload payload)
    {
        return Apply(index, text, new EditChange(offset, string.Empty, Marker, [], [new EditAttachment(0, payload)]));
    }

    private static string Apply(EditImageIndex index, string text, EditChange change)
    {
        return Apply(index, text, [change]);
    }

    private static string Apply(EditImageIndex index, string text, IReadOnlyList<EditChange> changes)
    {
        IReadOnlyList<EditChange> bound = index.Bind(changes);
        index.Commit(bound);
        return EditChangeSet.Apply(text, bound);
    }

    private IReadOnlyList<EditChange> CreateRandomChanges(Random random, string text, ref int created)
    {
        List<EditChange> changes = [];
        int cursor = 0;
        int count = random.Next(1, 4);
        for (int index = 0; index < count && cursor <= text.Length; index++)
        {
            int offset = random.Next(cursor, Math.Min(text.Length, cursor + 12) + 1);
            int removedLength = random.Next(0, Math.Min(text.Length - offset, 6) + 1);
            string removed = text.Substring(offset, removedLength);
            changes.Add(CreateRandomChange(random, offset, removed, ref created));
            cursor = offset + removedLength + 1;
        }

        return changes;
    }

    private EditChange CreateRandomChange(Random random, int offset, string removed, ref int created)
    {
        switch (random.Next(4))
        {
            case 0:
                created++;
                return new EditChange(offset, removed, Marker, [], [new EditAttachment(0, EditTestPayload.Light("image" + created))]);
            case 1:
                return new EditChange(offset, removed, "t" + Marker + "u");
            case 2:
                return new EditChange(offset, removed, string.Empty);
            default:
                return new EditChange(offset, removed, new string('x', random.Next(0, 4)));
        }
    }

    private static void AssertMarkersMatchText(string text, EditImageIndex index)
    {
        IReadOnlyList<int> markers = EditObjectMarker.IndexesIn(text);
        Assert.Equal(markers.Count, index.Count);
        for (int ordinal = 0; ordinal < markers.Count; ordinal++)
        {
            Assert.Equal(markers[ordinal], index.GetPosition(ordinal));
        }
    }
}
