namespace cScratch.Core.Tools.UnicodeEscapes;

/// <summary>An escape found in text: the character it names and how many characters of the text it spans.</summary>
internal readonly record struct UnicodeEscape(int CodePoint, int Length);
