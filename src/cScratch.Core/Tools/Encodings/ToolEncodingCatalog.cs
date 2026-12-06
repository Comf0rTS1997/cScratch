namespace cScratch.Core.Tools.Encodings;

/// <summary>Display names for the encodings and byte formats the tool dialogs offer.</summary>
public static class ToolEncodingCatalog
{
    public static IReadOnlyList<ToolOption<ToolEncoding>> Encodings { get; } =
    [
        new(ToolEncoding.Utf8, "UTF-8"),
        new(ToolEncoding.Utf16LittleEndian, "UTF-16 LE"),
        new(ToolEncoding.Utf16BigEndian, "UTF-16 BE"),
        new(ToolEncoding.Ascii, "ASCII"),
        new(ToolEncoding.Latin1, "Latin-1 (ISO-8859-1)"),
        new(ToolEncoding.Hex, "Hex"),
        new(ToolEncoding.Base64, "Base64"),
    ];

    public static IReadOnlyList<ToolOption<ToolEncodingFormat>> Formats { get; } =
    [
        new(ToolEncodingFormat.HexLower, "Hex (lowercase)"),
        new(ToolEncodingFormat.HexUpper, "Hex (uppercase)"),
        new(ToolEncodingFormat.Base64, "Base64"),
        new(ToolEncodingFormat.Base64Url, "Base64 (URL-safe)"),
    ];

    public static string GetDisplayName(ToolEncoding encoding)
    {
        return Encodings.First(option => option.Value == encoding).DisplayName;
    }

    public static string GetDisplayName(ToolEncodingFormat format)
    {
        return Formats.First(option => option.Value == format).DisplayName;
    }
}
