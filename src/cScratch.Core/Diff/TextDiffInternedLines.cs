namespace cScratch.Core.Diff;

/// <summary>Dense line ids for both sides; ids are below IdCount and equal exactly when lines compare equal.</summary>
internal sealed record TextDiffInternedLines(int[] Left, int[] Right, int IdCount);
