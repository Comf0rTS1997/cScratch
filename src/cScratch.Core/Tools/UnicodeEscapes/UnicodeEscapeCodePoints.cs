namespace cScratch.Core.Tools.UnicodeEscapes;

/// <summary>The limits of the Unicode code space that escapes are checked against.</summary>
internal static class UnicodeEscapeCodePoints
{
    public const int MaxCodePoint = 0x10FFFF;
    public const int FirstSupplementary = 0x10000;
    public const int FirstSurrogate = 0xD800;
    public const int LastSurrogate = 0xDFFF;

    public static bool IsSurrogate(long codePoint)
    {
        return codePoint is >= FirstSurrogate and <= LastSurrogate;
    }
}
