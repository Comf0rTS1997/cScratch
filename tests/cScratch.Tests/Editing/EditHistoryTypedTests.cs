using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditHistoryTypedTests
{
    private readonly EditTestTimeProvider time = new();

    [Fact]
    public void RecordTyped_SuccessiveInsertions_CoalesceIntoOneStep()
    {
        EditHistory history = new(EditHistoryOptions.Default, time);
        history.UpdateSelection(EditSelection.Caret(0));

        history.RecordTyped(new EditChange(0, string.Empty, "a"), EditSelection.Caret(1));
        history.RecordTyped(new EditChange(1, string.Empty, "b"), EditSelection.Caret(2));

        Assert.Equal(1, history.UndoCount);
        EditHistoryStep? step = history.Undo();
        Assert.Equal(new EditChange(0, "ab", string.Empty), Assert.Single(step!.Changes));
    }

    [Fact]
    public void RecordTyped_BackspaceAfterTyping_ShrinksTheSameStep()
    {
        EditHistory history = new(EditHistoryOptions.Default, time);
        history.RecordTyped(new EditChange(0, string.Empty, "ab"), EditSelection.Caret(2));

        history.RecordTyped(new EditChange(1, "b", string.Empty), EditSelection.Caret(1));

        Assert.Equal(1, history.UndoCount);
        Assert.Equal(new EditChange(0, "a", string.Empty), Assert.Single(history.Undo()!.Changes));
    }

    [Fact]
    public void RecordTyped_EmptyChange_RecordsNothing()
    {
        EditHistory history = new(EditHistoryOptions.Default, time);

        history.RecordTyped(new EditChange(0, string.Empty, string.Empty), EditSelection.Caret(0));

        Assert.False(history.CanUndo);
    }

    [Fact]
    public void RecordTyped_AfterAProgrammaticEdit_StartsANewStep()
    {
        EditHistory history = new(EditHistoryOptions.Default, time);
        history.RecordTyped(new EditChange(0, string.Empty, "a"), EditSelection.Caret(1));
        history.RecordProgrammatic([new EditChange(1, string.Empty, "z")], EditSelection.Caret(2));

        history.RecordTyped(new EditChange(2, string.Empty, "b"), EditSelection.Caret(3));

        Assert.Equal(3, history.UndoCount);
    }

    [Fact]
    public void RecordTyped_ClearsTheRedoSteps()
    {
        EditHistory history = new(EditHistoryOptions.Default, time);
        history.RecordProgrammatic([new EditChange(0, string.Empty, "a")], EditSelection.Caret(1));
        history.Undo();

        history.RecordTyped(new EditChange(0, string.Empty, "b"), EditSelection.Caret(1));

        Assert.False(history.CanRedo);
    }
}
