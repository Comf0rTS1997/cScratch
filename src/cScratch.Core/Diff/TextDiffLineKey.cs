namespace cScratch.Core.Diff;

/// <summary>Dictionary key for one line with its precomputed options-aware hash.</summary>
internal readonly record struct TextDiffLineKey(TextDiffLineTable Lines, int Line, int Hash);
