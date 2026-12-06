using System.Globalization;
using System.Text;

namespace cScratch.Core.Tools.UnicodeEscapes;

/// <summary>Spells characters as escapes in one pass, escaping a few extra characters wherever plain text next to an escape would be misread.</summary>
internal sealed class UnicodeEscapeWriter
{
    private const char Space = ' ';
    private const char FirstPrintableAscii = ' ';
    private const char LastPrintableAscii = '~';
    private const int MaxFormattedNumberLength = 16;
    private const int MaxInitialCapacity = 1 << 24;
    private const int SeparatorLength = 1;
    private const int ShortEscapeLength = 6;
    private const int ThirtyTwoBitEscapeLength = 10;
    private const int CssEscapeLength = 4;

    private readonly string text;
    private readonly UnicodeEscapeFormat format;
    private readonly bool separateWithSpaces;
    private readonly bool onlyNonAscii;
    private readonly EscapeShape shape;
    private readonly StringBuilder builder;
    private bool previousWasEscape;

    public UnicodeEscapeWriter(string text, UnicodeEscapeFormat format, bool separateWithSpaces, bool onlyNonAscii)
    {
        this.text = text;
        this.format = format;
        this.separateWithSpaces = separateWithSpaces;
        this.onlyNonAscii = onlyNonAscii;
        shape = ShapeOf(format);
        builder = new StringBuilder(EstimateCapacity(text.Length, format));
    }

    public string Write()
    {
        int index = 0;
        while (index < text.Length)
        {
            int codePoint = ReadCodePoint(index, out int length);
            int nextIndex = index + length;
            if (ShouldEscape(codePoint, nextIndex))
            {
                AppendEscape(codePoint, nextIndex);
            }
            else
            {
                builder.Append(text, index, length);
                previousWasEscape = false;
            }

            index = nextIndex;
        }

        return builder.ToString();
    }

    private static EscapeShape ShapeOf(UnicodeEscapeFormat format)
    {
        return format switch
        {
            UnicodeEscapeFormat.UnicodeNotation => new EscapeShape("U+", string.Empty, "X4"),
            UnicodeEscapeFormat.Utf16CodeUnits => new EscapeShape("\\u", string.Empty, "X4"),
            UnicodeEscapeFormat.BracedCodePoint => new EscapeShape("\\u{", "}", "X"),
            UnicodeEscapeFormat.Utf32CodePoint => new EscapeShape("\\U", string.Empty, "X8"),
            UnicodeEscapeFormat.HexEntity => new EscapeShape("&#x", ";", "X"),
            UnicodeEscapeFormat.DecimalEntity => new EscapeShape("&#", ";", "D"),
            UnicodeEscapeFormat.CssEscape => new EscapeShape("\\", string.Empty, "X"),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown escape format."),
        };
    }

    /// <summary>Sizes the builder for typical text, capped so a huge input does not reserve more than it likely needs.</summary>
    private static int EstimateCapacity(int textLength, UnicodeEscapeFormat format)
    {
        int escapeLength = format switch
        {
            UnicodeEscapeFormat.Utf32CodePoint => ThirtyTwoBitEscapeLength,
            UnicodeEscapeFormat.CssEscape => CssEscapeLength,
            _ => ShortEscapeLength,
        };

        return (int)Math.Min((long)textLength * (escapeLength + SeparatorLength), MaxInitialCapacity);
    }

    private static bool IsPrintableAscii(int codePoint)
    {
        return codePoint is >= FirstPrintableAscii and <= LastPrintableAscii;
    }

    private static bool IsPlainText(char character)
    {
        return character is > Space and <= LastPrintableAscii;
    }

    /// <summary>Reads a surrogate pair as one code point and a lone surrogate as its own code unit value.</summary>
    private int ReadCodePoint(int index, out int length)
    {
        char first = text[index];
        if (char.IsHighSurrogate(first) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
        {
            length = 2;
            return char.ConvertToUtf32(first, text[index + 1]);
        }

        length = 1;
        return first;
    }

    private bool ShouldEscape(int codePoint, int nextIndex)
    {
        if (!onlyNonAscii || !IsPrintableAscii(codePoint))
        {
            return true;
        }

        return previousWasEscape && MustEscapeAfterEscape(codePoint, nextIndex);
    }

    private bool MustEscapeAfterEscape(int codePoint, int nextIndex)
    {
        // The reader takes hex digits right after U+XXXX as more digits of that escape.
        if (format == UnicodeEscapeFormat.UnicodeNotation && char.IsAsciiHexDigit((char)codePoint))
        {
            return true;
        }

        // The reader drops spaces between two escapes, so a space survives only when plain text follows it.
        bool spaceSurvives = nextIndex >= text.Length || IsPlainText(text[nextIndex]);
        return codePoint == Space && format != UnicodeEscapeFormat.CssEscape && !spaceSurvives;
    }

    private void AppendEscape(int codePoint, int nextIndex)
    {
        if (separateWithSpaces && previousWasEscape)
        {
            builder.Append(Space);
        }

        if (format == UnicodeEscapeFormat.Utf16CodeUnits && codePoint >= UnicodeEscapeCodePoints.FirstSupplementary)
        {
            AppendSurrogatePair(codePoint);
        }
        else
        {
            AppendShaped(codePoint);
        }

        previousWasEscape = true;
        if (format == UnicodeEscapeFormat.CssEscape && NeedsCssTerminator(nextIndex))
        {
            builder.Append(Space);
        }
    }

    private void AppendSurrogatePair(int codePoint)
    {
        Span<char> units = stackalloc char[2];
        new Rune(codePoint).EncodeToUtf16(units);
        AppendShaped(units[0]);
        AppendShaped(units[1]);
    }

    private void AppendShaped(int number)
    {
        Span<char> digits = stackalloc char[MaxFormattedNumberLength];
        if (!number.TryFormat(digits, out int written, shape.NumberFormat, CultureInfo.InvariantCulture))
        {
            throw new InvalidOperationException("The number does not fit its buffer.");
        }

        builder.Append(shape.Prefix);
        builder.Append(digits[..written]);
        builder.Append(shape.Suffix);
    }

    /// <summary>A CSS escape swallows one space and continues through hex digits, so such text after it needs a space of its own.</summary>
    private bool NeedsCssTerminator(int nextIndex)
    {
        if (!onlyNonAscii || nextIndex >= text.Length)
        {
            return false;
        }

        char next = text[nextIndex];
        return IsPrintableAscii(next) && (char.IsAsciiHexDigit(next) || next == Space);
    }

    private readonly record struct EscapeShape(string Prefix, string Suffix, string NumberFormat);
}
