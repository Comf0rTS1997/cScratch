namespace cScratch.Core.Tools.Encodings;

/// <summary>How text maps to bytes; Hex and Base64 mean the text already spells out the bytes.</summary>
public enum ToolEncoding
{
    Utf8,
    Utf16LittleEndian,
    Utf16BigEndian,
    Ascii,
    Latin1,
    Hex,
    Base64,
}
