using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.UnicodeEscapes;

/// <summary>Recognises one escape at a position, rejecting an escape that is written correctly but does not name a character.</summary>
internal static class UnicodeEscapeReader
{
    private const char Backslash = '\\';
    private const char LowerU = 'u';
    private const char UpperU = 'U';
    private const char Plus = '+';
    private const char OpenBrace = '{';
    private const char CloseBrace = '}';
    private const char Ampersand = '&';
    private const char Hash = '#';
    private const char Semicolon = ';';
    private const int HexRadix = 16;
    private const int DecimalRadix = 10;
    private const int LetterDigitOffset = 10;
    private const int PrefixLength = 2;
    private const int UnitDigits = 4;
    private const int UnitEscapeLength = PrefixLength + UnitDigits;
    private const int PairEscapeLength = UnitEscapeLength * 2;
    private const int Utf32Digits = 8;
    private const int MinNotationDigits = 4;
    private const int MaxNotationDigits = 6;
    private const int MaxBracedDigits = 6;
    private const int UnlimitedDigits = int.MaxValue;
    private const int MaxQuotedLength = 24;
    private const string QuoteEllipsis = "...";

    // A digit run is cut off once it is past the last code point, so a very long run cannot overflow.
    private const long PastLastCodePoint = UnicodeEscapeCodePoints.MaxCodePoint + 1L;

    /// <summary>Returns false when no escape starts at the index, and throws when one starts there but names no character.</summary>
    public static bool TryRead(string text, int index, out UnicodeEscape escape)
    {
        escape = default;
        if (index >= text.Length)
        {
            return false;
        }

        return text[index] switch
        {
            Backslash => TryReadBackslash(text, index, out escape),
            LowerU or UpperU => TryReadNotation(text, index, out escape),
            Ampersand => TryReadEntity(text, index, out escape),
            _ => false,
        };
    }

    private static bool TryReadBackslash(string text, int index, out UnicodeEscape escape)
    {
        escape = default;
        if (index + 1 >= text.Length)
        {
            return false;
        }

        return text[index + 1] switch
        {
            LowerU => TryReadLowerU(text, index, out escape),
            UpperU => TryReadUtf32(text, index, out escape),
            _ => false,
        };
    }

    private static bool TryReadLowerU(string text, int index, out UnicodeEscape escape)
    {
        bool isBraced = index + PrefixLength < text.Length && text[index + PrefixLength] == OpenBrace;
        return isBraced ? TryReadBraced(text, index, out escape) : TryReadUtf16(text, index, out escape);
    }

    private static bool TryReadUtf16(string text, int index, out UnicodeEscape escape)
    {
        escape = default;
        if (!TryReadUnit(text, index, out char unit))
        {
            return false;
        }

        if (!char.IsSurrogate(unit))
        {
            escape = new UnicodeEscape(unit, UnitEscapeLength);
            return true;
        }

        if (char.IsLowSurrogate(unit))
        {
            throw HalfOfPair(text, index, UnitEscapeLength, false);
        }

        if (!TryReadUnit(text, index + UnitEscapeLength, out char low) || !char.IsLowSurrogate(low))
        {
            throw HalfOfPair(text, index, UnitEscapeLength, true);
        }

        escape = new UnicodeEscape(char.ConvertToUtf32(unit, low), PairEscapeLength);
        return true;
    }

    /// <summary>Reads \uXXXX, which is exactly four hex digits.</summary>
    private static bool TryReadUnit(string text, int index, out char unit)
    {
        unit = default;
        bool isUnit = index + 1 < text.Length && text[index] == Backslash && text[index + 1] == LowerU;
        if (!isUnit || ReadDigits(text, index + PrefixLength, HexRadix, UnitDigits, out long value) != UnitDigits)
        {
            return false;
        }

        unit = (char)value;
        return true;
    }

    private static bool TryReadBraced(string text, int index, out UnicodeEscape escape)
    {
        escape = default;
        int digitStart = index + PrefixLength + 1;
        int digits = ReadDigits(text, digitStart, HexRadix, MaxBracedDigits, out long value);
        int closeIndex = digitStart + digits;
        if (digits == 0 || closeIndex >= text.Length || text[closeIndex] != CloseBrace)
        {
            return false;
        }

        escape = Create(text, index, closeIndex + 1 - index, value);
        return true;
    }

    private static bool TryReadUtf32(string text, int index, out UnicodeEscape escape)
    {
        escape = default;
        if (ReadDigits(text, index + PrefixLength, HexRadix, Utf32Digits, out long value) != Utf32Digits)
        {
            return false;
        }

        escape = Create(text, index, PrefixLength + Utf32Digits, value);
        return true;
    }

    /// <summary>Reads U+X or u+X with four to six hex digits.</summary>
    private static bool TryReadNotation(string text, int index, out UnicodeEscape escape)
    {
        escape = default;
        if (index + 1 >= text.Length || text[index + 1] != Plus)
        {
            return false;
        }

        int digits = ReadDigits(text, index + PrefixLength, HexRadix, MaxNotationDigits, out long value);
        if (digits < MinNotationDigits)
        {
            return false;
        }

        escape = Create(text, index, PrefixLength + digits, value);
        return true;
    }

    /// <summary>Reads &amp;#xX; or &amp;#D; and needs the semicolon, because an entity without one is ambiguous.</summary>
    private static bool TryReadEntity(string text, int index, out UnicodeEscape escape)
    {
        escape = default;
        int digitStart = index + PrefixLength;
        if (digitStart >= text.Length || text[index + 1] != Hash)
        {
            return false;
        }

        bool isHex = text[digitStart] is 'x' or 'X';
        if (isHex)
        {
            digitStart++;
        }

        int digits = ReadDigits(text, digitStart, isHex ? HexRadix : DecimalRadix, UnlimitedDigits, out long value);
        int semicolonIndex = digitStart + digits;
        if (digits == 0 || semicolonIndex >= text.Length || text[semicolonIndex] != Semicolon)
        {
            return false;
        }

        escape = Create(text, index, semicolonIndex + 1 - index, value);
        return true;
    }

    private static UnicodeEscape Create(string text, int index, int length, long value)
    {
        if (value > UnicodeEscapeCodePoints.MaxCodePoint)
        {
            throw new ToolEncodingException($"{Quote(text, index, length)} at position {index + 1:N0} is above U+10FFFF, the last Unicode code point.");
        }

        if (UnicodeEscapeCodePoints.IsSurrogate(value))
        {
            throw new ToolEncodingException($"{Quote(text, index, length)} at position {index + 1:N0} is a surrogate code point, which isn't a character on its own.");
        }

        return new UnicodeEscape((int)value, length);
    }

    private static ToolEncodingException HalfOfPair(string text, int index, int length, bool isFirstHalf)
    {
        string quoted = Quote(text, index, length);
        string message = isFirstHalf
            ? $"{quoted} at position {index + 1:N0} starts a surrogate pair, but a \\uDC00 to \\uDFFF escape doesn't follow it."
            : $"{quoted} at position {index + 1:N0} ends a surrogate pair, but a \\uD800 to \\uDBFF escape doesn't come before it.";
        return new ToolEncodingException(message);
    }

    private static string Quote(string text, int index, int length)
    {
        return length > MaxQuotedLength ? text.Substring(index, MaxQuotedLength) + QuoteEllipsis : text.Substring(index, length);
    }

    /// <summary>Reads up to maxDigits digits and returns how many there were; a value past the last code point stays at one past it.</summary>
    private static int ReadDigits(string text, int start, int radix, int maxDigits, out long value)
    {
        value = 0;
        int count = 0;
        while (count < maxDigits && start + count < text.Length && TryGetDigit(text[start + count], radix, out int digit))
        {
            value = Math.Min((value * radix) + digit, PastLastCodePoint);
            count++;
        }

        return count;
    }

    private static bool TryGetDigit(char character, int radix, out int digit)
    {
        digit = 0;
        if (char.IsAsciiDigit(character))
        {
            digit = character - '0';
            return true;
        }

        if (radix != HexRadix || !char.IsAsciiHexDigit(character))
        {
            return false;
        }

        digit = char.ToLowerInvariant(character) - 'a' + LetterDigitOffset;
        return true;
    }
}
