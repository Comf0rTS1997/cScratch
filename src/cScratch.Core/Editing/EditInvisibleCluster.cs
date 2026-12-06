using System.Globalization;

namespace cScratch.Core.Editing;

/// <summary>Decides whether a joiner or variation selector inside a grapheme cluster is part of a legitimate sequence, so normal emoji are not marked.</summary>
internal static class EditInvisibleCluster
{
    private const int ZeroWidthNonJoiner = 0x200C;
    private const int EmojiModifierFirst = 0x1F3FB;
    private const int EmojiModifierLast = 0x1F3FF;
    private const int MongolianFirst = 0x1800;
    private const int MongolianLast = 0x18AF;

    // Approximates Extended_Pictographic; the reserved ranges are included because new emoji land there.
    private static readonly (int First, int Last)[] pictographRanges =
    [
        (0x00A9, 0x00A9),
        (0x00AE, 0x00AE),
        (0x203C, 0x203C),
        (0x2049, 0x2049),
        (0x2122, 0x2122),
        (0x2139, 0x2139),
        (0x2194, 0x2199),
        (0x21A9, 0x21AA),
        (0x231A, 0x231B),
        (0x2328, 0x2328),
        (0x2388, 0x2388),
        (0x23CF, 0x23CF),
        (0x23E9, 0x23F3),
        (0x23F8, 0x23FA),
        (0x24C2, 0x24C2),
        (0x25AA, 0x25AB),
        (0x25B6, 0x25B6),
        (0x25C0, 0x25C0),
        (0x25FB, 0x25FE),
        (0x2600, 0x27BF),
        (0x2934, 0x2935),
        (0x2B05, 0x2B07),
        (0x2B1B, 0x2B1C),
        (0x2B50, 0x2B50),
        (0x2B55, 0x2B55),
        (0x3030, 0x3030),
        (0x303D, 0x303D),
        (0x3297, 0x3297),
        (0x3299, 0x3299),
        (0x1F000, 0x1FAFF),
        (0x1FC00, 0x1FFFD),
    ];

    // Ideographic variation sequences and Mongolian free variation selectors are standard text, so the selector after these bases is not noise.
    private static readonly (int First, int Last)[] variationBaseRanges =
    [
        (MongolianFirst, MongolianLast),
        (0x3400, 0x4DBF),
        (0x4E00, 0x9FFF),
        (0xF900, 0xFAFF),
        (0x20000, 0x3FFFF),
    ];

    /// <summary>True when the candidate, found at an offset inside the cluster, is a sequence part rather than a stray hidden character.</summary>
    public static bool IsPartOfSequence(int candidate, ReadOnlySpan<char> cluster)
    {
        if (EditInvisibleClassifier.IsVariationSelector(candidate) && StartsWithVariationBase(cluster))
        {
            return true;
        }

        return EditInvisibleClassifier.IsEmojiJoiner(candidate) && ContainsEmoji(cluster);
    }

    /// <summary>True for code points that attach to the character before them instead of starting a cluster.</summary>
    public static bool ContinuesCluster(int codePoint)
    {
        if (codePoint is EditInvisibleClassifier.ZeroWidthJoiner or ZeroWidthNonJoiner
            || EditInvisibleClassifier.IsTag(codePoint)
            || (codePoint >= EmojiModifierFirst && codePoint <= EmojiModifierLast))
        {
            return true;
        }

        UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(codePoint);
        return category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.SpacingCombiningMark;
    }

    /// <summary>Reads the code point at the index; a lone surrogate is returned as itself.</summary>
    public static int ReadCodePoint(ReadOnlySpan<char> text, int index, out int units)
    {
        char first = text[index];
        if (char.IsHighSurrogate(first) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]))
        {
            units = 2;
            return char.ConvertToUtf32(first, text[index + 1]);
        }

        units = 1;
        return first;
    }

    private static bool ContainsEmoji(ReadOnlySpan<char> cluster)
    {
        int index = 0;
        while (index < cluster.Length)
        {
            int codePoint = ReadCodePoint(cluster, index, out int units);
            if (codePoint == EditInvisibleClassifier.CombiningEnclosingKeycap || IsInRanges(pictographRanges, codePoint))
            {
                return true;
            }

            index += units;
        }

        return false;
    }

    private static bool StartsWithVariationBase(ReadOnlySpan<char> cluster)
    {
        return cluster.Length > 0 && IsInRanges(variationBaseRanges, ReadCodePoint(cluster, 0, out _));
    }

    private static bool IsInRanges((int First, int Last)[] ranges, int codePoint)
    {
        foreach ((int first, int last) in ranges)
        {
            if (codePoint >= first && codePoint <= last)
            {
                return true;
            }
        }

        return false;
    }
}
