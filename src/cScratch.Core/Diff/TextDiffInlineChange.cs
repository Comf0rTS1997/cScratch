namespace cScratch.Core.Diff;

/// <summary>Segments covering the whole left and right text of one modified line pair.</summary>
internal readonly record struct TextDiffInlineChange(TextDiffSegment[] Left, TextDiffSegment[] Right);
