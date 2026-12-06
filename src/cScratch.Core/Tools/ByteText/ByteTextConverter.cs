using System.Text;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.ByteText;

/// <summary>Converts text to and from hex or binary spellings of its bytes, strictly: a character or byte the encoding cannot handle is an error.</summary>
public sealed class ByteTextConverter
{
    private readonly ByteTextEncodingCatalog catalog;

    public ByteTextConverter(ByteTextEncodingCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        this.catalog = catalog;
    }

    /// <summary>Encodes the text without a byte order mark and spells the bytes, optionally as one space-separated group per byte.</summary>
    public string ToByteText(string text, ByteTextEncoding encoding, ByteTextOutputFormat format, bool groupIntoBytes)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(encoding);
        byte[] bytes = Encode(text, encoding);
        return ByteTextFormatter.Format(bytes, format, groupIntoBytes);
    }

    /// <summary>Reads hex or binary text as bytes, ignoring whitespace, and decodes them; empty text gives empty text.</summary>
    public string ToText(string byteText, ByteTextEncoding encoding, ByteTextInputFormat format)
    {
        ArgumentNullException.ThrowIfNull(byteText);
        ArgumentNullException.ThrowIfNull(encoding);
        byte[] bytes = ByteTextParser.Parse(byteText, format);
        return Decode(bytes, encoding);
    }

    private static string DescribeUnrepresentable(EncoderFallbackException exception, ByteTextEncoding encoding)
    {
        int codePoint = exception.IsUnknownSurrogate()
            ? char.ConvertToUtf32(exception.CharUnknownHigh, exception.CharUnknownLow)
            : exception.CharUnknown;
        string location = exception.Index >= 0 ? $"Character {exception.Index + 1:N0}" : "A character";
        return $"{location} ({ByteTextCharacters.Describe(codePoint)}) can't be represented in {encoding.DisplayName}.";
    }

    private static string DescribeInvalidBytes(DecoderFallbackException exception, ByteTextEncoding encoding)
    {
        return exception.Index >= 0
            ? $"Byte {exception.Index + 1:N0} isn't valid {encoding.DisplayName} text."
            : $"The bytes aren't valid {encoding.DisplayName} text.";
    }

    private byte[] Encode(string text, ByteTextEncoding encoding)
    {
        try
        {
            return catalog.CreateStrict(encoding).GetBytes(text);
        }
        catch (EncoderFallbackException exception)
        {
            throw new ToolEncodingException(DescribeUnrepresentable(exception, encoding), exception);
        }
    }

    private string Decode(byte[] bytes, ByteTextEncoding encoding)
    {
        if (bytes.Length % encoding.CodeUnitBytes != 0)
        {
            throw new ToolEncodingException($"{encoding.DisplayName} needs a multiple of {encoding.CodeUnitBytes} bytes, but the text has {bytes.Length:N0}.");
        }

        try
        {
            return catalog.CreateStrict(encoding).GetString(bytes);
        }
        catch (DecoderFallbackException exception)
        {
            throw new ToolEncodingException(DescribeInvalidBytes(exception, encoding), exception);
        }
    }
}
