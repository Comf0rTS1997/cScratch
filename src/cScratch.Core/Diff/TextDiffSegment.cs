namespace cScratch.Core.Diff;

/// <summary>A span of one modified line, in UTF-16 units from the start of the line text.</summary>
public readonly record struct TextDiffSegment(int Offset, int Length, TextDiffSegmentKind Kind);
