namespace cScratch.Compare;

/// <summary>The choices made in a compare view, so a pop-out window can open with the same ones.</summary>
public sealed record CompareSettings(
    int LeftIndex,
    int RightIndex,
    bool IgnoreWhitespace,
    bool IgnoreCase,
    int SelectedGranularityIndex,
    bool CollapseUnchanged,
    bool WrapLines);
