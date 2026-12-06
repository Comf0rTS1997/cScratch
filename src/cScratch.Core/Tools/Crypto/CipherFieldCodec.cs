using cScratch.Core.Tools.Encodings;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Parses and formats dialog fields, naming the field in every error the user sees.</summary>
internal static class CipherFieldCodec
{
    public const string InputLabel = "Input text";
    public const string CiphertextLabel = "Ciphertext";
    public const string DecryptedLabel = "Decrypted data";
    public const string KeyLabel = "Key";
    public const string SaltLabel = "Salt";
    public const string AssociatedDataLabel = "Associated data";

    private const string WrongSettingsHint = "The key or settings may be wrong; choose Hex or Base64 as the plaintext encoding to see the raw bytes.";

    public static byte[] Parse(string value, ToolEncoding encoding, string label)
    {
        try
        {
            return ToolEncodingConverter.GetBytes(value, encoding);
        }
        catch (ToolEncodingException exception)
        {
            throw new CipherException($"{label}: {exception.Message}", exception);
        }
    }

    /// <summary>Parses a field during validation, reporting a malformed value as a problem instead of throwing.</summary>
    public static bool TryParse(string value, ToolEncoding encoding, string label, ICollection<string> problems, out byte[] bytes)
    {
        try
        {
            bytes = ToolEncodingConverter.GetBytes(value, encoding);
            return true;
        }
        catch (ToolEncodingException exception)
        {
            problems.Add($"{label}: {exception.Message}");
            bytes = [];
            return false;
        }
    }

    public static byte[] ParseCiphertext(string text, ToolEncodingFormat format)
    {
        try
        {
            return ToolEncodingConverter.Parse(text, format);
        }
        catch (ToolEncodingException exception)
        {
            throw new CipherException($"{CiphertextLabel}: {exception.Message}", exception);
        }
    }

    public static string FormatPlaintext(ReadOnlySpan<byte> bytes, ToolEncoding encoding)
    {
        try
        {
            return ToolEncodingConverter.GetString(bytes, encoding);
        }
        catch (ToolEncodingException exception)
        {
            throw new CipherException($"{DecryptedLabel}: {exception.Message} {WrongSettingsHint}", exception);
        }
    }
}
