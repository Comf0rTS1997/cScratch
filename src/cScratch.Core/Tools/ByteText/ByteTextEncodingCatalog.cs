using System.Text;

namespace cScratch.Core.Tools.ByteText;

/// <summary>Every character encoding the runtime knows, the common ones first, with strict conversion that never substitutes characters.</summary>
public sealed class ByteTextEncodingCatalog
{
    public const int Utf8CodePage = 65001;
    public const int Utf16LittleEndianCodePage = 1200;
    public const int Utf16BigEndianCodePage = 1201;
    public const int Utf32LittleEndianCodePage = 12000;
    public const int Utf32BigEndianCodePage = 12001;
    public const int AsciiCodePage = 20127;
    public const int Latin1CodePage = 28591;
    public const int Windows1252CodePage = 1252;

    // UTF-7 is disabled in .NET because it is unsafe, so it cannot be offered.
    private const int Utf7CodePage = 65000;

    public ByteTextEncodingCatalog()
    {
        // The in-box provider keeps its tables inside the runtime, so registering it needs no file or network access.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Encodings = BuildEncodings();
    }

    public IReadOnlyList<ByteTextEncoding> Encodings { get; }

    public int IndexOf(int codePage)
    {
        for (int index = 0; index < Encodings.Count; index++)
        {
            if (Encodings[index].CodePage == codePage)
            {
                return index;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(codePage), codePage, "The code page is not one of the encodings.");
    }

    /// <summary>Returns an encoding that throws on a character it cannot represent and on bytes it cannot read, and writes no byte order mark.</summary>
    public Encoding CreateStrict(ByteTextEncoding encoding)
    {
        ArgumentNullException.ThrowIfNull(encoding);
        return Encoding.GetEncoding(encoding.CodePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
    }

    private static IReadOnlyList<ByteTextEncoding> BuildEncodings()
    {
        ByteTextEncoding[] common =
        [
            new(Utf8CodePage, "UTF-8"),
            new(Utf16LittleEndianCodePage, "UTF-16 LE"),
            new(Utf16BigEndianCodePage, "UTF-16 BE"),
            new(Utf32LittleEndianCodePage, "UTF-32 LE"),
            new(Utf32BigEndianCodePage, "UTF-32 BE"),
            new(AsciiCodePage, "ASCII"),
            new(Latin1CodePage, "Latin-1 (ISO-8859-1)"),
            new(Windows1252CodePage, "Windows-1252"),
        ];
        HashSet<int> commonCodePages = [.. common.Select(encoding => encoding.CodePage)];
        IEnumerable<ByteTextEncoding> others = Encoding.GetEncodings()
            .Where(info => info.CodePage != Utf7CodePage && !commonCodePages.Contains(info.CodePage))
            .DistinctBy(info => info.CodePage)
            .Select(info => new ByteTextEncoding(info.CodePage, $"{info.DisplayName} [{info.Name}]"))
            .OrderBy(encoding => encoding.DisplayName, StringComparer.OrdinalIgnoreCase);
        return [.. common, .. others];
    }
}
