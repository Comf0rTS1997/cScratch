using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditDocumentTests
{
    private readonly EditTestTimeProvider time = new();

    [Fact]
    public void ApplyProgrammatic_ReplacesTextAndBumpsTheVersion()
    {
        EditDocument document = CreateDocument("hello");
        long before = document.Version;

        document.ApplyProgrammatic([new EditChange(0, "hello", "hi")], EditSelection.Caret(2));

        Assert.Equal("hi", document.GetText());
        Assert.Equal(before + 1, document.Version);
    }

    [Fact]
    public void ApplyProgrammatic_NoChanges_KeepsTheVersion()
    {
        EditDocument document = CreateDocument("hello");
        long before = document.Version;

        document.ApplyProgrammatic([], EditSelection.Caret(0));

        Assert.Equal(before, document.Version);
    }

    [Fact]
    public void RecordTyped_QuickSuccessiveEdits_UndoAsOneStep()
    {
        EditDocument document = CreateDocument("ab");

        document.RecordTyped(new EditChange(2, string.Empty, "c"), EditSelection.Caret(3));
        time.Advance(TimeSpan.FromMilliseconds(100));
        document.RecordTyped(new EditChange(3, string.Empty, "d"), EditSelection.Caret(4));
        EditHistoryStep? step = document.Undo();

        Assert.NotNull(step);
        Assert.Equal("ab", document.GetText());
        Assert.False(document.CanUndo);
    }

    [Fact]
    public void RecordTyped_AfterTheIdleGap_StartsANewUndoStep()
    {
        EditDocument document = CreateDocument("ab");
        document.RecordTyped(new EditChange(2, string.Empty, "c"), EditSelection.Caret(3));
        time.Advance(TimeSpan.FromSeconds(5));
        document.RecordTyped(new EditChange(3, string.Empty, "d"), EditSelection.Caret(4));

        document.Undo();

        Assert.Equal("abc", document.GetText());
    }

    [Fact]
    public void Undo_ThenRedo_RestoresTheText()
    {
        EditDocument document = CreateDocument("one two");
        document.ApplyProgrammatic([new EditChange(0, "one", "1"), new EditChange(4, "two", "2")], EditSelection.Caret(3));

        EditHistoryStep? undone = document.Undo();
        string afterUndo = document.GetText();
        EditHistoryStep? redone = document.Redo();

        Assert.NotNull(undone);
        Assert.NotNull(redone);
        Assert.Equal("one two", afterUndo);
        Assert.Equal("1 2", document.GetText());
    }

    [Fact]
    public void Undo_WithNothingToUndo_ReturnsNull()
    {
        EditDocument document = CreateDocument("a");

        Assert.Null(document.Undo());
    }

    [Fact]
    public void Undo_RestoresTheSelectionFromBeforeTheEdit()
    {
        EditDocument document = CreateDocument("hello");
        document.UpdateSelection(new EditSelection(1, 3));
        document.ApplyProgrammatic([new EditChange(1, "ell", "ipp")], EditSelection.Caret(4));

        EditHistoryStep? step = document.Undo();

        Assert.Equal(new EditSelection(1, 3), step?.Selection);
    }

    [Fact]
    public void Changed_ReportsChangesLineChangesAndKind()
    {
        EditDocument document = CreateDocument("ab\ncd");
        EditDocumentChangedEventArgs? raised = null;
        document.Changed += (_, e) => raised = e;

        document.RecordTyped(new EditChange(2, string.Empty, "\n"), EditSelection.Caret(3));

        Assert.NotNull(raised);
        Assert.Equal(EditDocumentChangeKind.Typed, raised.Kind);
        Assert.Single(raised.Changes);
        Assert.Equal(new EditLineChange(0, 1, 2), Assert.Single(raised.LineChanges));
        Assert.Equal(3, document.Lines.LineCount);
    }

    [Fact]
    public void ApplyProgrammatic_ManyChanges_ReportsOneChangeOfAllLines()
    {
        string text = string.Join("\n", Enumerable.Repeat("a", 30));
        EditDocument document = CreateDocument(text);
        EditDocumentChangedEventArgs? raised = null;
        document.Changed += (_, e) => raised = e;
        List<EditChange> changes = [];
        for (int line = 0; line < 30; line++)
        {
            changes.Add(new EditChange(line * 2, "a", "bb"));
        }

        document.ApplyProgrammatic(changes, EditSelection.Caret(0));

        Assert.Equal(new EditLineChange(0, 30, 30), Assert.Single(raised!.LineChanges));
        Assert.Equal(30, document.Lines.LineCount);
        Assert.Equal("bb", document.GetLineText(29));
    }

    [Fact]
    public void ApplyProgrammatic_ChangeThatDoesNotMatch_ThrowsAndKeepsTheText()
    {
        EditDocument document = CreateDocument("abc");

        Assert.Throws<InvalidOperationException>(() => document.ApplyProgrammatic([new EditChange(0, "x", "y")], EditSelection.Caret(0)));

        Assert.Equal("abc", document.GetText());
    }

    [Fact]
    public void GetLineText_ReturnsTheLineWithoutItsLineFeed()
    {
        EditDocument document = CreateDocument("first\nsecond\n");

        Assert.Equal("first", document.GetLineText(0));
        Assert.Equal("second", document.GetLineText(1));
        Assert.Equal(string.Empty, document.GetLineText(2));
    }

    [Fact]
    public void Binder_SeesChangesBeforeTheyAreApplied()
    {
        EditDocument document = CreateDocument("abc");
        RecordingBinder binder = new();
        document.Binder = binder;

        document.ApplyProgrammatic([new EditChange(0, "a", "z")], EditSelection.Caret(1));
        document.Undo();

        Assert.Equal(["bind:abc", "commit:abc", "commit:zbc"], binder.Calls);
    }

    private EditDocument CreateDocument(string text)
    {
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, time));
        document.Reset(text);
        return document;
    }

    private sealed class RecordingBinder : IEditChangeBinder
    {
        public List<string> Calls { get; } = [];

        public IReadOnlyList<EditChange> Bind(EditBuffer text, IReadOnlyList<EditChange> changes)
        {
            Calls.Add("bind:" + text);
            return changes;
        }

        public void Commit(EditBuffer text, IReadOnlyList<EditChange> changes)
        {
            Calls.Add("commit:" + text);
        }
    }
}
