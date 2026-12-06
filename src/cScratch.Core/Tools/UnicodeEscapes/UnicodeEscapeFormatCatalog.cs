namespace cScratch.Core.Tools.UnicodeEscapes;

/// <summary>Display names for the escape notations the Unicode escape page offers.</summary>
public static class UnicodeEscapeFormatCatalog
{
    public static IReadOnlyList<ToolOption<UnicodeEscapeFormat>> Formats { get; } =
    [
        new(UnicodeEscapeFormat.UnicodeNotation, "U+XXXX (Unicode standard)"),
        new(UnicodeEscapeFormat.Utf16CodeUnits, "\\uXXXX (JSON, JavaScript, C#, Java)"),
        new(UnicodeEscapeFormat.BracedCodePoint, "\\u{X} (JavaScript, Rust, Swift)"),
        new(UnicodeEscapeFormat.Utf32CodePoint, "\\UXXXXXXXX (C, C++, Python)"),
        new(UnicodeEscapeFormat.HexEntity, "&#xX; (HTML and XML, hex)"),
        new(UnicodeEscapeFormat.DecimalEntity, "&#D; (HTML and XML, decimal)"),
        new(UnicodeEscapeFormat.CssEscape, "\\X (CSS)"),
    ];
}
