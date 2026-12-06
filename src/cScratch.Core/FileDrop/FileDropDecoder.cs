using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Unicode;

namespace cScratch.Core.FileDrop;

/// <summary>Decodes the bytes of any dropped file as text: by byte order mark, else as UTF-8, else with a legacy encoding.</summary>
public sealed class FileDropDecoder
{
    /// <summary>Shown for every zero character, so the editor text never holds one.</summary>
    public const char NullSymbol = '␀';

    private const char NullCharacter = '\0';

    // The UTF-32 little-endian mark begins with the whole UTF-16 little-endian mark, so it has to be tried first.
    private static readonly Encoding[] markedEncodings =
    [
        Encoding.UTF32,
        Encoding.Unicode,
        Encoding.BigEndianUnicode,
        new UTF32Encoding(true, true),
        Encoding.UTF8
    ];

    private readonly Encoding legacyEncoding;

    public FileDropDecoder(Encoding legacyEncoding)
    {
        ArgumentNullException.ThrowIfNull(legacyEncoding);
        this.legacyEncoding = legacyEncoding;
    }

    public string Decode(ReadOnlySpan<byte> bytes)
    {
        string decoded = FindMark(bytes, out Encoding? markedEncoding)
            ? markedEncoding.GetString(bytes[markedEncoding.Preamble.Length..])
            : DecodeWithoutMark(bytes);
        return decoded.Replace(NullCharacter, NullSymbol);
    }

    private static bool FindMark(ReadOnlySpan<byte> bytes, [NotNullWhen(true)] out Encoding? encoding)
    {
        foreach (Encoding candidate in markedEncodings)
        {
            if (bytes.StartsWith(candidate.Preamble))
            {
                encoding = candidate;
                return true;
            }
        }

        encoding = null;
        return false;
    }

    private string DecodeWithoutMark(ReadOnlySpan<byte> bytes)
    {
        return Utf8.IsValid(bytes) ? Encoding.UTF8.GetString(bytes) : legacyEncoding.GetString(bytes);
    }
}
