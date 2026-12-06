namespace cScratch.Compare;

/// <summary>The text and mark colour of one editor selection at the moment it was captured.</summary>
public sealed record CompareSelectionSnapshot(string Text, int ColorIndex);
