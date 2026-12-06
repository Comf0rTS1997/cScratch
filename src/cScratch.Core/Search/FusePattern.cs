// Ported from fuse-swift (https://github.com/IvanMathy/fuse-swift), MIT, Copyright (c) 2017 Kirollos Risk.
namespace cScratch.Core.Search;

/// <summary>A lowered search pattern with its bitap match mask and per-character position masks.</summary>
internal sealed class FusePattern
{
    private const int BitsPerMask = sizeof(long) * 8;

    /// <summary>The longest pattern whose match mask still fits one machine word.</summary>
    public const int MaxLength = BitsPerMask;

    private FusePattern(string text, long mask, IReadOnlyDictionary<char, long> alphabet)
    {
        Text = text;
        Mask = mask;
        Alphabet = alphabet;
    }

    public string Text { get; }

    public int Length => Text.Length;

    public long Mask { get; }

    public IReadOnlyDictionary<char, long> Alphabet { get; }

    /// <summary>Returns null for an empty query, which fuse-swift treats as matching nothing.</summary>
    public static FusePattern? Create(string query)
    {
        ArgumentNullException.ThrowIfNull(query);

        string text = query.ToLowerInvariant();
        if (text.Length == 0)
        {
            return null;
        }

        return new FusePattern(text, ShiftLeft(1, text.Length - 1), CalculateAlphabet(text));
    }

    /// <summary>Mirrors Swift's smart shift, which yields zero once the count reaches the word width.</summary>
    public static long ShiftLeft(long value, int count)
    {
        return count >= BitsPerMask ? 0 : value << count;
    }

    private static Dictionary<char, long> CalculateAlphabet(string text)
    {
        Dictionary<char, long> alphabet = [];
        for (int i = 0; i < text.Length; i++)
        {
            alphabet[text[i]] = alphabet.GetValueOrDefault(text[i]) | ShiftLeft(1, text.Length - i - 1);
        }

        return alphabet;
    }
}
