namespace cScratch.Core.Editing;

/// <summary>Delta undo history: memory grows with the edits, not the document; typing bursts coalesce, programmatic edits are discrete.</summary>
public sealed class EditHistory
{
    private readonly EditHistoryOptions options;
    private readonly TimeProvider timeProvider;
    private readonly LinkedList<Entry> undoEntries = new();
    private readonly Stack<Entry> redoEntries = new();
    private long storedCharacters;
    private bool isBurstOpen;
    private LinkedListNode<Entry>? burstNode;
    private long lastTypingTimestamp;
    private EditSelection burstSelection;

    public EditHistory(EditHistoryOptions options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.MaxEntries);
        ArgumentOutOfRangeException.ThrowIfNegative(options.MaxTotalCharacters);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.TypingIdleGap, TimeSpan.Zero);
        this.options = options;
        this.timeProvider = timeProvider;
    }

    /// <summary>Latest known selection, recorded as the selection to restore when the next edit is undone.</summary>
    public EditSelection Selection { get; private set; }

    public bool CanUndo => undoEntries.Count > 0;

    public bool CanRedo => redoEntries.Count > 0;

    public int UndoCount => undoEntries.Count;

    public int RedoCount => redoEntries.Count;

    /// <summary>Characters held by all undo and redo entries, which is what the caps bound.</summary>
    public long StoredCharacters => storedCharacters;

    public void UpdateSelection(EditSelection selection)
    {
        Selection = selection;
    }

    /// <summary>Records a user edit, merging it into the open burst when it follows quickly at the previous edit's caret; returns the change found.</summary>
    public EditTextChange RecordTyping(string oldText, string newText, EditSelection selectionAfter)
    {
        return RecordTyping(oldText, newText, selectionAfter, static found => found);
    }

    /// <summary>Like the plain overload, but lets bind attach the payloads of embedded objects to the change before it is stored.</summary>
    public EditTextChange RecordTyping(string oldText, string newText, EditSelection selectionAfter, Func<EditChange, EditChange> bind)
    {
        ArgumentNullException.ThrowIfNull(oldText);
        ArgumentNullException.ThrowIfNull(newText);
        ArgumentNullException.ThrowIfNull(bind);
        long now = timeProvider.GetTimestamp();
        EditTextChange change = EditTextDiff.ComputeAt(oldText, newText, isBurstOpen ? burstSelection : Selection);
        if (change.IsEmpty)
        {
            Selection = selectionAfter;
            return change;
        }

        CommitTyping(change, bind(EditChange.FromDiff(oldText, newText, change)), selectionAfter, now);
        return change;
    }

    /// <summary>Records a user edit whose change is already known, so no texts are compared; it coalesces into typing bursts like RecordTyping.</summary>
    public void RecordTyped(EditChange change, EditSelection selectionAfter)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (change.IsEmpty)
        {
            Selection = selectionAfter;
            return;
        }

        CommitTyping(new EditTextChange(change.Offset, change.RemovedText.Length, change.InsertedText.Length), change, selectionAfter, timeProvider.GetTimestamp());
    }

    /// <summary>Records changes made by code as one undo step; they must be ascending and refer to the text before the edit.</summary>
    public void RecordProgrammatic(IReadOnlyList<EditChange> changes, EditSelection selectionAfter)
    {
        ArgumentNullException.ThrowIfNull(changes);
        CloseBurst();
        if (changes.Count > 0)
        {
            AddEntry(new Entry(changes.ToArray(), Selection, selectionAfter));
        }

        Selection = selectionAfter;
    }

    /// <summary>Drops every undo and redo step, for when the steps no longer match the document.</summary>
    public void Clear()
    {
        CloseBurst();
        undoEntries.Clear();
        redoEntries.Clear();
        storedCharacters = 0;
    }

    /// <summary>Returns what to apply to undo the newest step, or null when there is nothing to undo.</summary>
    public EditHistoryStep? Undo()
    {
        CloseBurst();
        if (undoEntries.Last is not { } newest)
        {
            return null;
        }

        undoEntries.RemoveLast();
        redoEntries.Push(newest.Value);
        Selection = newest.Value.SelectionBefore;
        return new EditHistoryStep(EditChangeSet.Invert(newest.Value.Changes), Selection);
    }

    /// <summary>Returns what to apply to redo the last undone step, or null when there is nothing to redo.</summary>
    public EditHistoryStep? Redo()
    {
        CloseBurst();
        if (!redoEntries.TryPop(out Entry? next))
        {
            return null;
        }

        undoEntries.AddLast(next);
        TrimUndo();
        Selection = next.SelectionAfter;
        return new EditHistoryStep(next.Changes, Selection);
    }

    private void CommitTyping(EditTextChange change, EditChange delta, EditSelection selectionAfter, long now)
    {
        if (!TryCoalesce(change, delta, selectionAfter, now))
        {
            burstNode = AddEntry(new Entry([delta], Selection, selectionAfter));
        }

        Selection = selectionAfter;
        isBurstOpen = true;
        lastTypingTimestamp = now;
        burstSelection = selectionAfter;
    }

    private bool TryCoalesce(EditTextChange change, EditChange delta, EditSelection selectionAfter, long now)
    {
        if (!isBurstOpen
            || burstNode is null
            || burstNode != undoEntries.Last
            || timeProvider.GetElapsedTime(lastTypingTimestamp, now) >= options.TypingIdleGap
            || !EditTextDiff.Touches(change, burstSelection)
            || !burstNode.Value.Changes[0].TryMergeWithNext(delta, out EditChange? merged))
        {
            return false;
        }

        Entry previous = burstNode.Value;
        storedCharacters -= previous.Size;
        undoEntries.RemoveLast();
        burstNode = null;
        if (!merged.IsEmpty)
        {
            burstNode = AddEntry(new Entry([merged], previous.SelectionBefore, selectionAfter));
        }

        return true;
    }

    private LinkedListNode<Entry>? AddEntry(Entry entry)
    {
        ClearRedo();
        LinkedListNode<Entry> node = undoEntries.AddLast(entry);
        storedCharacters += entry.Size;
        TrimUndo();
        return node.List is null ? null : node;
    }

    private void CloseBurst()
    {
        isBurstOpen = false;
        burstNode = null;
    }

    private void ClearRedo()
    {
        foreach (Entry entry in redoEntries)
        {
            storedCharacters -= entry.Size;
        }

        redoEntries.Clear();
    }

    private void TrimUndo()
    {
        while (undoEntries.First is { } oldest && IsOverLimit())
        {
            undoEntries.RemoveFirst();
            storedCharacters -= oldest.Value.Size;
        }
    }

    private bool IsOverLimit()
    {
        return undoEntries.Count > options.MaxEntries || storedCharacters > options.MaxTotalCharacters;
    }

    private sealed record Entry(IReadOnlyList<EditChange> Changes, EditSelection SelectionBefore, EditSelection SelectionAfter)
    {
        public long Size { get; } = Changes.Sum(change => change.Size);
    }
}
