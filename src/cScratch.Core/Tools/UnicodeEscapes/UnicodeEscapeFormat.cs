namespace cScratch.Core.Tools.UnicodeEscapes;

/// <summary>The notation an escape is written in.</summary>
public enum UnicodeEscapeFormat
{
    /// <summary>U+XXXX, the notation of the Unicode standard.</summary>
    UnicodeNotation,

    /// <summary>One \uXXXX per UTF-16 code unit, so a supplementary character is a surrogate pair.</summary>
    Utf16CodeUnits,

    /// <summary>\u{X}, the code point in braces.</summary>
    BracedCodePoint,

    /// <summary>\UXXXXXXXX, always eight digits.</summary>
    Utf32CodePoint,

    /// <summary>&amp;#xX;, the HTML and XML hex entity.</summary>
    HexEntity,

    /// <summary>&amp;#D;, the HTML and XML decimal entity.</summary>
    DecimalEntity,

    /// <summary>\X, the CSS escape.</summary>
    CssEscape,
}
