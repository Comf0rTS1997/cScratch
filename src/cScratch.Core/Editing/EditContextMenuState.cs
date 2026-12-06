namespace cScratch.Core.Editing;

/// <summary>Which context menu items are shown and which are enabled; the split items and their separator are shown together.</summary>
public readonly record struct EditContextMenuState(
    bool ShowSplit,
    bool ShowCompare,
    bool ShowReadImage,
    bool CanUndo,
    bool CanRedo,
    bool CanCut,
    bool CanCopy,
    bool CanPaste,
    bool CanSelectAll)
{
    /// <summary>Comparing needs at least two selections.</summary>
    public const int MinimumCompareSelections = 2;

    public static EditContextMenuState From(EditContextMenuInput input)
    {
        bool canEdit = !input.IsEditingSuspended;
        return new EditContextMenuState(
            ShowSplit: input.CanSplit,
            ShowCompare: input.SelectionCount >= MinimumCompareSelections,
            ShowReadImage: input.HasImage,
            CanUndo: canEdit && input.CanUndo,
            CanRedo: canEdit && input.CanRedo,
            CanCut: canEdit && input.HasSelection,
            CanCopy: input.HasSelection,
            CanPaste: canEdit && input.CanPaste,
            CanSelectAll: input.HasText);
    }
}
