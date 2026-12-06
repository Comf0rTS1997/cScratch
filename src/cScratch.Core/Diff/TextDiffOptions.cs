namespace cScratch.Core.Diff;

/// <summary>Comparison settings; differences that are ignored neither split lines apart nor get highlighted.</summary>
/// <param name="IgnoreWhitespace">Trims each line and treats every inner whitespace run as a single space.</param>
/// <param name="IgnoreCase">Compares lines and tokens with ordinal case-insensitive equality.</param>
/// <param name="IgnoreLineEndings">Treats CRLF, LF, CR and a missing final line ending as equal.</param>
/// <param name="Granularity">Unit used to highlight changes inside modified lines.</param>
public sealed record TextDiffOptions(bool IgnoreWhitespace, bool IgnoreCase, bool IgnoreLineEndings, TextDiffGranularity Granularity);
