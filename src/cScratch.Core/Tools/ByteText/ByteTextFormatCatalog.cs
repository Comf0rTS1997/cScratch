namespace cScratch.Core.Tools.ByteText;

/// <summary>Display names for the byte spellings the byte text pages offer.</summary>
public static class ByteTextFormatCatalog
{
    public static IReadOnlyList<ToolOption<ByteTextOutputFormat>> OutputFormats { get; } =
    [
        new(ByteTextOutputFormat.HexLower, "Hex (lowercase)"),
        new(ByteTextOutputFormat.HexUpper, "Hex (uppercase)"),
        new(ByteTextOutputFormat.Binary, "Binary"),
    ];

    public static IReadOnlyList<ToolOption<ByteTextInputFormat>> InputFormats { get; } =
    [
        new(ByteTextInputFormat.Hex, "Hex"),
        new(ByteTextInputFormat.Binary, "Binary"),
    ];
}
