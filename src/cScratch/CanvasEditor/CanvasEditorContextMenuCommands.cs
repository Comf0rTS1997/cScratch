namespace cScratch.Editor;

/// <summary>What each item of the context menu does; the split commands get the position the menu was opened at.</summary>
internal sealed record CanvasEditorContextMenuCommands(
    Action<int> Split,
    Action<int> SplitAndCompare,
    Action Compare,
    Action<ScratchEditorImage> ReadImage,
    Action Undo,
    Action Redo,
    Action Cut,
    Action Copy,
    Func<Task> Paste,
    Action SelectAll);
