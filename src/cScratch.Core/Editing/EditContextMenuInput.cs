namespace cScratch.Core.Editing;

/// <summary>What the editor knows at the moment its context menu opens; SelectionCount is the marks plus the live selection.</summary>
public readonly record struct EditContextMenuInput(
    int SelectionCount,
    bool CanSplit,
    bool HasImage,
    bool HasSelection,
    bool HasText,
    bool IsEditingSuspended,
    bool CanUndo,
    bool CanRedo,
    bool CanPaste);
