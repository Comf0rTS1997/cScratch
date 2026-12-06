namespace cScratch.Core.Tools.UnicodeEscapes;

/// <summary>Converts text to and from Unicode escapes; every code point from U+0000 to U+10FFFF is covered, and nothing is dropped or replaced.</summary>
public sealed class UnicodeEscapeConverter
{
    /// <summary>Spells each character as an escape, or leaves printable ASCII as it is when only non-ASCII characters are wanted.</summary>
    public string ToEscapes(string text, UnicodeEscapeFormat format, bool separateWithSpaces, bool onlyNonAscii)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new UnicodeEscapeWriter(text, format, separateWithSpaces, onlyNonAscii).Write();
    }

    /// <summary>Replaces every recognised escape with its character and keeps all other text, and rejects an escape that does not name a character.</summary>
    public UnicodeEscapeDecoding ToText(string escapes)
    {
        ArgumentNullException.ThrowIfNull(escapes);
        return UnicodeEscapeParser.Parse(escapes);
    }
}
