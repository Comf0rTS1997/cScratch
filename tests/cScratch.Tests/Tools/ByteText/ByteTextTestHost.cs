using cScratch.Core.Tools.ByteText;

namespace cScratch.Tests.Tools.ByteText;

/// <summary>One catalog and converter for all byte text tests, because building the encoding list is not free.</summary>
internal static class ByteTextTestHost
{
    public const int ShiftJisCodePage = 932;
    public const int Utf7CodePage = 65000;

    public static ByteTextEncodingCatalog Catalog { get; } = new();

    public static ByteTextConverter Converter { get; } = new(Catalog);

    public static ByteTextEncoding Encoding(int codePage)
    {
        return Catalog.Encodings[Catalog.IndexOf(codePage)];
    }

    public static string ToByteText(string text, int codePage, ByteTextOutputFormat format, bool groupIntoBytes)
    {
        return Converter.ToByteText(text, Encoding(codePage), format, groupIntoBytes);
    }

    public static string ToText(string byteText, int codePage, ByteTextInputFormat format)
    {
        return Converter.ToText(byteText, Encoding(codePage), format);
    }
}
