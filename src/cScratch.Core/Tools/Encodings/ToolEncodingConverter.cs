using System.Buffers.Text;
using System.Text;

namespace cScratch.Core.Tools.Encodings;

/// <summary>Converts between user-entered text and bytes for the crypto, hash and QR tools.</summary>
public static class ToolEncodingConverter
{
    private const string HexPrefix = "0x";
    private const int HexDigitsPerByte = 2;
    private const int Base64QuantumChars = 4;
    private const int Base64QuantumBytes = 3;
    private const int Base64MaxPaddingChars = 2;
    private const char Base64Padding = '=';

    private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, true);
    private static readonly Encoding StrictUtf16LittleEndian = new UnicodeEncoding(false, false, true);
    private static readonly Encoding StrictUtf16BigEndian = new UnicodeEncoding(true, false, true);
    private static readonly Encoding StrictAscii = Encoding.GetEncoding("us-ascii", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
    private static readonly Encoding StrictLatin1 = Encoding.GetEncoding("iso-8859-1", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);

    /// <summary>Turns user text into bytes; Hex and Base64 decode the text instead of encoding it.</summary>
    public static byte[] GetBytes(string text, ToolEncoding encoding)
    {
        ArgumentNullException.ThrowIfNull(text);
        return encoding switch
        {
            ToolEncoding.Hex => ParseHex(text),
            ToolEncoding.Base64 => ParseBase64(text),
            _ => EncodeText(text, encoding),
        };
    }

    /// <summary>Turns bytes back into text, failing loudly when they are not valid in the chosen character set.</summary>
    public static string GetString(ReadOnlySpan<byte> bytes, ToolEncoding encoding)
    {
        return encoding switch
        {
            ToolEncoding.Hex => Convert.ToHexStringLower(bytes),
            ToolEncoding.Base64 => Convert.ToBase64String(bytes),
            _ => DecodeText(bytes, encoding),
        };
    }

    public static string Format(ReadOnlySpan<byte> bytes, ToolEncodingFormat format)
    {
        return format switch
        {
            ToolEncodingFormat.HexLower => Convert.ToHexStringLower(bytes),
            ToolEncodingFormat.HexUpper => Convert.ToHexString(bytes),
            ToolEncodingFormat.Base64 => Convert.ToBase64String(bytes),
            ToolEncodingFormat.Base64Url => Base64Url.EncodeToString(bytes),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown byte format."),
        };
    }

    public static byte[] Parse(string text, ToolEncodingFormat format)
    {
        ArgumentNullException.ThrowIfNull(text);
        return format is ToolEncodingFormat.HexLower or ToolEncodingFormat.HexUpper ? ParseHex(text) : ParseBase64(text);
    }

    /// <summary>Parses hex digits, ignoring whitespace and an optional 0x prefix.</summary>
    public static byte[] ParseHex(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ReadOnlySpan<char> source = text.AsSpan().Trim();
        if (source.StartsWith(HexPrefix, StringComparison.OrdinalIgnoreCase))
        {
            source = source[HexPrefix.Length..];
        }

        char[] digits = new char[source.Length];
        int count = 0;
        for (int index = 0; index < source.Length; index++)
        {
            char current = source[index];
            if (char.IsWhiteSpace(current))
            {
                continue;
            }

            if (!char.IsAsciiHexDigit(current))
            {
                throw new ToolEncodingException($"'{current}' is not a hex digit.");
            }

            digits[count++] = current;
        }

        if (count % HexDigitsPerByte != 0)
        {
            throw new ToolEncodingException("Hex text must have an even number of digits.");
        }

        return Convert.FromHexString(digits.AsSpan(0, count));
    }

    /// <summary>Parses standard or URL-safe Base64, ignoring whitespace and tolerating missing padding.</summary>
    public static byte[] ParseBase64(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        char[] chars = new char[text.Length + Base64MaxPaddingChars];
        int count = 0;
        foreach (char current in text)
        {
            if (char.IsWhiteSpace(current))
            {
                continue;
            }

            chars[count++] = current switch
            {
                '-' => '+',
                '_' => '/',
                _ => current,
            };
        }

        int remainder = count % Base64QuantumChars;
        if (remainder == 1)
        {
            throw new ToolEncodingException("The text is not valid Base64.");
        }

        while (remainder is > 0 and < Base64QuantumChars)
        {
            chars[count++] = Base64Padding;
            remainder++;
        }

        byte[] buffer = new byte[count / Base64QuantumChars * Base64QuantumBytes];
        if (!Convert.TryFromBase64Chars(chars.AsSpan(0, count), buffer, out int written))
        {
            throw new ToolEncodingException("The text is not valid Base64.");
        }

        return written == buffer.Length ? buffer : buffer[..written];
    }

    private static byte[] EncodeText(string text, ToolEncoding encoding)
    {
        try
        {
            return GetTextEncoding(encoding).GetBytes(text);
        }
        catch (EncoderFallbackException exception)
        {
            string name = ToolEncodingCatalog.GetDisplayName(encoding);
            throw new ToolEncodingException($"The text contains characters that {name} can't represent.", exception);
        }
    }

    private static string DecodeText(ReadOnlySpan<byte> bytes, ToolEncoding encoding)
    {
        try
        {
            return GetTextEncoding(encoding).GetString(bytes);
        }
        catch (DecoderFallbackException exception)
        {
            string name = ToolEncodingCatalog.GetDisplayName(encoding);
            throw new ToolEncodingException($"The bytes aren't valid {name} text.", exception);
        }
    }

    private static Encoding GetTextEncoding(ToolEncoding encoding)
    {
        return encoding switch
        {
            ToolEncoding.Utf8 => StrictUtf8,
            ToolEncoding.Utf16LittleEndian => StrictUtf16LittleEndian,
            ToolEncoding.Utf16BigEndian => StrictUtf16BigEndian,
            ToolEncoding.Ascii => StrictAscii,
            ToolEncoding.Latin1 => StrictLatin1,
            _ => throw new ArgumentOutOfRangeException(nameof(encoding), encoding, "Not a character encoding."),
        };
    }
}
