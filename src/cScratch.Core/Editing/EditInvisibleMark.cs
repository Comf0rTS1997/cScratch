namespace cScratch.Core.Editing;

/// <summary>One marked character, counted in UTF-16 units so it lines up with document positions.</summary>
public readonly record struct EditInvisibleMark(int Position, int Length, EditInvisibleKind Kind);
