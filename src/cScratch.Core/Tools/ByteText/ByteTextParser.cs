using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.ByteText;

/// <summary>Reads hex or binary text back into bytes in one pass, ignoring all whitespace.</summary>
internal static class ByteTextParser
{
    private const int BitsPerByte = 8;
    private const int HexDigitsPerByte = 2;
    private const int BitsPerHexDigit = 4;
    private const int LetterDigitOffset = 10;
    private const byte HighestBit = 0x80;

    public static byte[] Parse(string text, ByteTextInputFormat format)
    {
        ArgumentNullException.ThrowIfNull(text);
        return format switch
        {
            ByteTextInputFormat.Hex => ParseHex(text),
            ByteTextInputFormat.Binary => ParseBinary(text),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown byte format."),
        };
    }

    private static byte[] ParseBinary(string text)
    {
        // A byte takes at least eight characters, so one more than an eighth of the text always fits the bytes.
        byte[] buffer = new byte[(text.Length / BitsPerByte) + 1];
        int bitCount = 0;
        for (int index = 0; index < text.Length; index++)
        {
            char current = text[index];
            if (char.IsWhiteSpace(current))
            {
                continue;
            }

            if (current is not ('0' or '1'))
            {
                throw UnexpectedCharacter(text, index, "0 or 1");
            }

            if (current == '1')
            {
                buffer[bitCount / BitsPerByte] |= (byte)(HighestBit >> (bitCount % BitsPerByte));
            }

            bitCount++;
        }

        if (bitCount % BitsPerByte != 0)
        {
            throw new ToolEncodingException($"The text has {bitCount:N0} bits, but whole bytes need a multiple of {BitsPerByte}.");
        }

        return buffer[..(bitCount / BitsPerByte)];
    }

    private static byte[] ParseHex(string text)
    {
        // A byte takes at least two characters, so one more than half the text always fits the bytes.
        byte[] buffer = new byte[(text.Length / HexDigitsPerByte) + 1];
        int digitCount = 0;
        bool atGroupStart = true;
        for (int index = 0; index < text.Length; index++)
        {
            char current = text[index];
            if (char.IsWhiteSpace(current))
            {
                atGroupStart = true;
                continue;
            }

            if (atGroupStart && IsHexPrefix(text, index))
            {
                index++;
                atGroupStart = false;
                continue;
            }

            atGroupStart = false;
            if (!char.IsAsciiHexDigit(current))
            {
                throw UnexpectedCharacter(text, index, "a hex digit");
            }

            StoreDigit(buffer, digitCount, HexValue(current));
            digitCount++;
        }

        if (digitCount % HexDigitsPerByte != 0)
        {
            throw new ToolEncodingException($"The text has {digitCount:N0} hex digits, but each byte needs {HexDigitsPerByte}.");
        }

        return buffer[..(digitCount / HexDigitsPerByte)];
    }

    private static bool IsHexPrefix(string text, int index)
    {
        return text[index] == '0' && index + 1 < text.Length && text[index + 1] is 'x' or 'X';
    }

    private static void StoreDigit(byte[] buffer, int digitIndex, int value)
    {
        int byteIndex = digitIndex / HexDigitsPerByte;
        if (digitIndex % HexDigitsPerByte == 0)
        {
            buffer[byteIndex] = (byte)(value << BitsPerHexDigit);
            return;
        }

        buffer[byteIndex] |= (byte)value;
    }

    private static int HexValue(char digit)
    {
        return char.IsAsciiDigit(digit) ? digit - '0' : char.ToLowerInvariant(digit) - 'a' + LetterDigitOffset;
    }

    private static ToolEncodingException UnexpectedCharacter(string text, int index, string expected)
    {
        string character = ByteTextCharacters.Describe(ByteTextCharacters.CodePointAt(text, index));
        return new ToolEncodingException($"{character} at position {index + 1:N0} isn't {expected}.");
    }
}
