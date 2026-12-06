using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

/// <summary>Keeps text, image index and history in step the way the editor does, so tests can check that undo brings objects back.</summary>
internal sealed class EditObjectDriver
{
    private static readonly string marker = EditObjectMarker.Character.ToString();

    private readonly EditImageIndex index = new();

    public EditObjectDriver(EditHistory history, string text)
    {
        History = history;
        Text = text;
    }

    public EditHistory History { get; }

    public string Text { get; private set; }

    public IReadOnlyList<(int Position, IEditPayload? Payload)> Objects => Enumerable.Range(0, index.Count)
        .Select(ordinal => (Position: index.GetPosition(ordinal), Payload: index.GetPayload(ordinal)))
        .ToArray();

    public IEditPayload?[] Payloads => Objects.Select(location => location.Payload).ToArray();

    public static string Marked(string before, string after)
    {
        return before + marker + after;
    }

    public void InsertObject(int offset, int removedLength, IEditPayload payload)
    {
        EditChange change = new(
            offset,
            Text.Substring(offset, removedLength),
            marker,
            [],
            [new EditAttachment(0, payload)]);
        Replace([change], EditSelection.Caret(offset + 1));
    }

    public void Replace(IReadOnlyList<EditChange> changes, EditSelection selectionAfter)
    {
        IReadOnlyList<EditChange> bound = index.Bind(changes);
        History.RecordProgrammatic(bound, selectionAfter);
        index.Commit(bound);
        Text = EditChangeSet.Apply(Text, bound);
    }

    public void Type(string newText, int caret)
    {
        EditChange? bound = null;
        string oldText = Text;
        History.RecordTyping(
            oldText,
            newText,
            EditSelection.Caret(caret),
            found =>
            {
                bound = index.Bind([found])[0];
                return bound;
            });
        if (bound is not null)
        {
            index.Commit([bound]);
        }

        Text = newText;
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

        index.Commit(step.Changes);
        Text = EditChangeSet.Apply(Text, step.Changes);
        return step.Selection;
    }
}
