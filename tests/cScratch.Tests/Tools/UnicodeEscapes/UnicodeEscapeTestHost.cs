using System.Text;
using cScratch.Core.Tools.UnicodeEscapes;

namespace cScratch.Tests.Tools.UnicodeEscapes;

/// <summary>One converter and the shared sample texts for all Unicode escape tests.</summary>
internal static class UnicodeEscapeTestHost
{
    public const string Emoji = "\U0001F600";
    public const string LastCodePoint = "\U0010FFFF";
    private const int ScalarValueCount = 0x110000;

    public static UnicodeEscapeConverter Converter { get; } = new();

    /// <summary>Every format the decoder reads back; CSS escapes are write-only.</summary>
    public static UnicodeEscapeFormat[] DecodableFormats { get; } =
    [
        UnicodeEscapeFormat.UnicodeNotation,
        UnicodeEscapeFormat.Utf16CodeUnits,
        UnicodeEscapeFormat.BracedCodePoint,
        UnicodeEscapeFormat.Utf32CodePoint,
        UnicodeEscapeFormat.HexEntity,
        UnicodeEscapeFormat.DecimalEntity,
    ];

    public static string Encode(string text, UnicodeEscapeFormat format)
    {
        return Converter.ToEscapes(text, format, true, false);
    }

    public static string Encode(string text, UnicodeEscapeFormat format, bool separateWithSpaces, bool onlyNonAscii)
    {
        return Converter.ToEscapes(text, format, separateWithSpaces, onlyNonAscii);
    }

    public static string Decode(string escapes)
    {
        return Converter.ToText(escapes).Text;
    }

    /// <summary>Every Unicode scalar value from U+0000 to U+10FFFF, in order, with surrogate code points left out because they are not characters.</summary>
    public static string AllScalarValues()
    {
        StringBuilder builder = new(ScalarValueCount * 2);
        for (int codePoint = 0; codePoint < ScalarValueCount; codePoint++)
        {
            if (Rune.IsValid(codePoint))
            {
                builder.Append(new Rune(codePoint));
            }
        }

        return builder.ToString();
    }
}
