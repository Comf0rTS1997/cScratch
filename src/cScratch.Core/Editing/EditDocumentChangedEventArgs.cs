namespace cScratch.Core.Editing;

/// <summary>What one text change did: the changes in the coordinates of the text before it, and how they moved the lines in order.</summary>
public sealed class EditDocumentChangedEventArgs : EventArgs
{
    /// <summary>Change sets above this size are reported as one change of all lines, because tracking each would cost more than a rebuild.</summary>
    public const int MaxTrackedChanges = 8;

    public EditDocumentChangedEventArgs(EditDocumentChangeKind kind, IReadOnlyList<EditChange> changes, IReadOnlyList<EditLineChange> lineChanges)
    {
        Kind = kind;
        Changes = changes;
        LineChanges = lineChanges;
    }

    public EditDocumentChangeKind Kind { get; }

    /// <summary>Ascending, non-overlapping changes whose offsets refer to the text before the change.</summary>
    public IReadOnlyList<EditChange> Changes { get; }

    /// <summary>Each entry refers to the lines after the entries before it; apply them in order.</summary>
    public IReadOnlyList<EditLineChange> LineChanges { get; }
}
