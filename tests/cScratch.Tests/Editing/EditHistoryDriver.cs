using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

/// <summary>Keeps a document string in step with an EditHistory the way the editor does, so tests can check real undo results.</summary>
internal sealed class EditHistoryDriver
{
    public EditHistoryDriver(EditHistory history, string text)
    {
        History = history;
        Text = text;
    }

    public EditHistory History { get; }

    public string Text { get; private set; }

    public void Type(string newText, int caret)
    {
        History.RecordTyping(Text, newText, EditSelection.Caret(caret));
        Text = newText;
    }

    public void TypeAtEnd(string newText)
    {
        Type(newText, newText.Length);
    }

    public void Replace(string newText, EditSelection selectionAfter)
    {
        History.RecordProgrammatic(EditChangeSet.Diff(Text, newText), selectionAfter);
        Text = newText;
    }

    public void Replace(IReadOnlyList<EditChange> changes, EditSelection selectionAfter)
    {
        History.RecordProgrammatic(changes, selectionAfter);
        Text = EditChangeSet.Apply(Text, changes);
    }

    public EditSelection? Undo()
    {
        return Restore(History.Undo());
    }

    public EditSelection? Redo()
    {
        return Restore(History.Redo());
    }

    private EditSelection? Restore(EditHistoryStep? step)
    {
        if (step is null)
        {
            return null;
        }

        Text = EditChangeSet.Apply(Text, step.Changes);
        return step.Selection;
    }
}
