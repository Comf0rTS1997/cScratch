using System.Text;

namespace cScratch.Core.Tools.ByteText;

/// <summary>Spells bytes as hex or binary text in one pass.</summary>
internal static class ByteTextFormatter
{
    private const string HexDigitsLower = "0123456789abcdef";
    private const string HexDigitsUpper = "0123456789ABCDEF";
    private const int BitsPerByte = 8;
    private const int HexDigitsPerByte = 2;
    private const int BitsPerHexDigit = 4;
    private const int HexDigitMask = 0x0F;
    private const char GroupSeparator = ' ';

    public static string Format(ReadOnlySpan<byte> bytes, ByteTextOutputFormat format, bool groupIntoBytes)
    {
        if (bytes.IsEmpty)
        {
            return string.Empty;
        }

        int digitsPerByte = format == ByteTextOutputFormat.Binary ? BitsPerByte : HexDigitsPerByte;
        int separatorCount = groupIntoBytes ? bytes.Length - 1 : 0;
        StringBuilder builder = new((bytes.Length * digitsPerByte) + separatorCount);
        for (int index = 0; index < bytes.Length; index++)
        {
            if (groupIntoBytes && index > 0)
            {
                builder.Append(GroupSeparator);
            }

            AppendByte(builder, bytes[index], format);
        }

        return builder.ToString();
    }

    private static void AppendByte(StringBuilder builder, byte value, ByteTextOutputFormat format)
    {
        switch (format)
        {
            case ByteTextOutputFormat.Binary:
                AppendBits(builder, value);
                break;
            case ByteTextOutputFormat.HexLower:
                AppendHex(builder, value, HexDigitsLower);
                break;
            case ByteTextOutputFormat.HexUpper:
                AppendHex(builder, value, HexDigitsUpper);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown byte format.");
        }
    }

    private static void AppendBits(StringBuilder builder, byte value)
    {
        for (int bit = BitsPerByte - 1; bit >= 0; bit--)
        {
            builder.Append(((value >> bit) & 1) == 1 ? '1' : '0');
        }
    }

    private static void AppendHex(StringBuilder builder, byte value, string digits)
    {
        builder.Append(digits[value >> BitsPerHexDigit]);
        builder.Append(digits[value & HexDigitMask]);
    }
}
