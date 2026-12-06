namespace cScratch.Tools;

/// <summary>The options of a Unicode escape page at the moment a conversion starts, so a result can tell whether it is still current.</summary>
public sealed record UnicodeEscapeConvertOptions(int FormatIndex, bool SeparateWithSpaces, bool OnlyNonAscii);
