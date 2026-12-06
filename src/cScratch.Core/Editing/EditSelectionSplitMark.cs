namespace cScratch.Core.Editing;

/// <summary>A kept selection together with the colour index it is shown in.</summary>
public readonly record struct EditSelectionSplitMark(EditSelection Span, int ColorIndex);
