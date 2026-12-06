namespace cScratch.Core.Editing;

/// <summary>The first and last document position of a visual row; IsLastRow is true for the final row of its paragraph.</summary>
public readonly record struct EditRowBounds(int Start, int End, bool IsLastRow);
