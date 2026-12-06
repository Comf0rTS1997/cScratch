namespace cScratch.Core.Tools.UnicodeEscapes;

/// <summary>The text with every escape replaced by its character, and how many escapes there were.</summary>
public sealed record UnicodeEscapeDecoding(string Text, int EscapeCount);
