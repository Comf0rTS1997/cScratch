namespace cScratch.Core.Tools.ByteText;

/// <summary>A character encoding the byte text tools offer, identified by its code page.</summary>
public sealed record ByteTextEncoding(int CodePage, string DisplayName)
{
    private const int Utf16CodeUnitBytes = 2;
    private const int Utf32CodeUnitBytes = 4;
    private const int SingleByteCodeUnit = 1;

    /// <summary>The byte count the encoding's data must be a multiple of, which is one for encodings with no fixed-size unit.</summary>
    public int CodeUnitBytes => CodePage switch
    {
        ByteTextEncodingCatalog.Utf16LittleEndianCodePage or ByteTextEncodingCatalog.Utf16BigEndianCodePage => Utf16CodeUnitBytes,
        ByteTextEncodingCatalog.Utf32LittleEndianCodePage or ByteTextEncodingCatalog.Utf32BigEndianCodePage => Utf32CodeUnitBytes,
        _ => SingleByteCodeUnit,
    };
}
