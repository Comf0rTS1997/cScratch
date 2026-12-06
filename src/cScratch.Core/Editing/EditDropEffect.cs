namespace cScratch.Core.Editing;

/// <summary>What a drop does with the dragged data, as flags when a drag source lists what it allows.</summary>
[Flags]
public enum EditDropEffect
{
    None = 0,
    Copy = 1,
    Move = 2,
}
