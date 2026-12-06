namespace cScratch.Core.Diff;

/// <summary>Dictionary key for a word token inside a source text, with its precomputed hash.</summary>
internal readonly record struct TextDiffTokenKey(string Text, int Start, int Length, int Hash);
