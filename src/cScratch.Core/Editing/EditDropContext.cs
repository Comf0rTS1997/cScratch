namespace cScratch.Core.Editing;

/// <summary>Everything that decides which effect a drop over the editor gets.</summary>
public readonly record struct EditDropContext(
    EditDropEffect Allowed,
    bool IsOwnDrag,
    bool IsCopyRequested,
    bool IsEditingSuspended,
    bool IsOverOrigin);
