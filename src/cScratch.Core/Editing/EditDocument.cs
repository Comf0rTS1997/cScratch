namespace cScratch.Core.Editing;

/// <summary>The text of the canvas editor with its line table, version and undo history; every text change goes through here.</summary>
public sealed class EditDocument
{
    private readonly EditHistory history;
    private readonly EditBuffer buffer = EditBuffer.Empty();
    private readonly EditLineTable lines = new();

    public EditDocument(EditHistory history)
    {
        ArgumentNullException.ThrowIfNull(history);
        this.history = history;
    }

    /// <summary>Raised after every text change, with the changes and how they moved the lines.</summary>
    public event EventHandler<EditDocumentChangedEventArgs>? Changed;

    /// <summary>Binds the payloads of embedded objects to the changes that remove or insert them; null when the document holds none.</summary>
    public IEditChangeBinder? Binder { get; set; }

    public EditLineTable Lines => lines;

    public int Length => buffer.Length;

    /// <summary>Changes on every text change and never for anything else.</summary>
    public long Version { get; private set; }

    public bool CanUndo => history.CanUndo;

    public bool CanRedo => history.CanRedo;

    public string GetText()
    {
        return buffer.ToString();
    }

    public string GetText(int start, int length)
    {
        return buffer.GetText(start, length);
    }

    public char CharAt(int index)
    {
        return buffer.CharAt(index);
    }

    /// <summary>Text of the line without its line feed.</summary>
    public string GetLineText(int line)
    {
        return buffer.GetText(lines.GetLineStart(line), lines.GetLineLength(line));
    }

    public void UpdateSelection(EditSelection selection)
    {
        history.UpdateSelection(selection);
    }

    /// <summary>Replaces the whole text without an undo step and forgets the history, for loading a text that is not an edit.</summary>
    public void Reset(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        history.Clear();
        history.UpdateSelection(EditSelection.Caret(0));
        string current = buffer.ToString();
        if (current.Length > 0 || text.Length > 0)
        {
            Apply([new EditChange(0, current, text)], EditDocumentChangeKind.Reset);
        }
    }
    /// <summary>Applies a change the user typed or deleted; quick successive ones share one undo step.</summary>
    public void RecordTyped(EditChange change, EditSelection selectionAfter)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (change.IsEmpty)
        {
            history.RecordTyped(change, selectionAfter);
            return;
        }

        IReadOnlyList<EditChange> bound = Bind([change]);
        Apply(bound, EditDocumentChangeKind.Typed);
        history.RecordTyped(bound[0], selectionAfter);
    }

    /// <summary>Applies changes made by code or by a command as one undo step; the changes must be ascending and refer to the current text.</summary>
    public void ApplyProgrammatic(IReadOnlyList<EditChange> changes, EditSelection selectionAfter)
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (changes.Count == 0)
        {
            history.RecordProgrammatic(changes, selectionAfter);
            return;
        }

        IReadOnlyList<EditChange> bound = Bind(changes);
        Apply(bound, EditDocumentChangeKind.Programmatic);
        history.RecordProgrammatic(bound, selectionAfter);
    }

    /// <summary>Undoes the newest step and returns it, or returns null when there is nothing to undo.</summary>
    public EditHistoryStep? Undo()
    {
        return ApplyStep(history.Undo(), EditDocumentChangeKind.Undo);
    }

    /// <summary>Redoes the last undone step and returns it, or returns null when there is nothing to redo.</summary>
    public EditHistoryStep? Redo()
    {
        return ApplyStep(history.Redo(), EditDocumentChangeKind.Redo);
    }

    private EditHistoryStep? ApplyStep(EditHistoryStep? step, EditDocumentChangeKind kind)
    {
        if (step is null)
        {
            return null;
        }

        try
        {
            Binder?.Commit(buffer, step.Changes);
            Apply(step.Changes, kind);
        }
        catch (InvalidOperationException)
        {
            // The steps no longer match the text, so they are dropped before the failure is reported.
            history.Clear();
            throw;
        }

        return step;
    }

    private IReadOnlyList<EditChange> Bind(IReadOnlyList<EditChange> changes)
    {
        if (Binder is not { } binder)
        {
            return changes;
        }

        buffer.Validate(changes);
        IReadOnlyList<EditChange> bound = binder.Bind(buffer, changes);
        binder.Commit(buffer, bound);
        return bound;
    }

    private void Apply(IReadOnlyList<EditChange> changes, EditDocumentChangeKind kind)
    {
        buffer.Validate(changes);
        IReadOnlyList<EditLineChange> lineChanges = changes.Count > EditDocumentChangedEventArgs.MaxTrackedChanges
            ? ApplyAndRebuildLines(changes)
            : ApplyAndTrackLines(changes);
        Version++;
        Changed?.Invoke(this, new EditDocumentChangedEventArgs(kind, changes, lineChanges));
    }

    private IReadOnlyList<EditLineChange> ApplyAndRebuildLines(IReadOnlyList<EditChange> changes)
    {
        int oldLineCount = lines.LineCount;
        buffer.Apply(changes);
        lines.Rebuild(buffer.ToString());
        return [new EditLineChange(0, oldLineCount, lines.LineCount)];
    }

    private List<EditLineChange> ApplyAndTrackLines(IReadOnlyList<EditChange> changes)
    {
        List<EditLineChange> lineChanges = new(changes.Count);
        int shift = 0;
        foreach (EditChange change in changes)
        {
            lineChanges.Add(lines.Apply(change.Offset + shift, change.RemovedText.Length, change.InsertedText));
            shift += change.Delta;
        }

        buffer.Apply(changes);
        return lineChanges;
    }
}
