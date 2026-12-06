namespace cScratch.Core.Editing;

/// <summary>A position found for a point; IsUpstream is set when the point lies at the end of a wrapped row, so the caret stays on that row.</summary>
public readonly record struct EditHitResult(int Position, bool IsUpstream);
