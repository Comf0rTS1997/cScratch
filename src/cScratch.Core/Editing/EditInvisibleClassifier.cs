using System.Globalization;

namespace cScratch.Core.Editing;

/// <summary>Decides from a single code point whether the editor marks it as a space, a tab, an unusual space or an invisible character.</summary>
public static class EditInvisibleClassifier
{
    /// <summary>Zero-width joiner, which emoji sequences use to glue pictographs together.</summary>
    internal const int ZeroWidthJoiner = 0x200D;

    /// <summary>Enclosing keycap that turns a digit or symbol into an emoji.</summary>
    internal const int CombiningEnclosingKeycap = 0x20E3;

    private const int MaxCodePoint = 0x10FFFF;
    private const int AsciiLimit = 0x80;
    private const int Space = 0x20;
    private const int Tab = 0x09;
    private const int NoBreakSpace = 0x00A0;
    private const int OghamSpaceMark = 0x1680;
    private const int EnSpace = 0x2000;
    private const int HairSpace = 0x200A;
    private const int NarrowNoBreakSpace = 0x202F;
    private const int MediumMathematicalSpace = 0x205F;
    private const int IdeographicSpace = 0x3000;
    private const int CombiningGraphemeJoiner = 0x034F;
    private const int LineSeparator = 0x2028;
    private const int ParagraphSeparator = 0x2029;
    private const int MongolianFreeVariationFirst = 0x180B;
    private const int MongolianFreeVariationLast = 0x180D;
    private const int VariationSelectorFirst = 0xFE00;
    private const int VariationSelectorLast = 0xFE0F;
    private const int VariationSelectorSupplementFirst = 0xE0100;
    private const int VariationSelectorSupplementLast = 0xE01EF;
    private const int TagFirst = 0xE0020;
    private const int TagLast = 0xE007F;

    /// <summary>The kind of mark a code point gets; code points outside the Unicode range get none.</summary>
    public static EditInvisibleKind Classify(int codePoint)
    {
        if (codePoint < AsciiLimit)
        {
            return ClassifyAscii(codePoint);
        }

        if (codePoint > MaxCodePoint)
        {
            return EditInvisibleKind.None;
        }

        if (IsUnusualSpace(codePoint))
        {
            return EditInvisibleKind.UnusualSpace;
        }

        return IsInvisible(codePoint) ? EditInvisibleKind.Invisible : EditInvisibleKind.None;
    }

    /// <summary>Spaces that look like a normal space but are not one, such as the no-break space and the ideographic space.</summary>
    public static bool IsUnusualSpace(int codePoint)
    {
        return codePoint is NoBreakSpace or OghamSpaceMark or NarrowNoBreakSpace or MediumMathematicalSpace or IdeographicSpace
            || (codePoint >= EnSpace && codePoint <= HairSpace);
    }

    /// <summary>Characters with no width of their own: every format character, the line and paragraph separators, the combining grapheme joiner and the variation selectors.</summary>
    public static bool IsInvisible(int codePoint)
    {
        if (codePoint < 0 || codePoint > MaxCodePoint)
        {
            return false;
        }

        return codePoint is CombiningGraphemeJoiner or LineSeparator or ParagraphSeparator
            || IsVariationSelector(codePoint)
            || CharUnicodeInfo.GetUnicodeCategory(codePoint) == UnicodeCategory.Format;
    }

    /// <summary>Variation selectors, including the Mongolian free ones and the supplementary range.</summary>
    internal static bool IsVariationSelector(int codePoint)
    {
        return (codePoint >= MongolianFreeVariationFirst && codePoint <= MongolianFreeVariationLast)
            || (codePoint >= VariationSelectorFirst && codePoint <= VariationSelectorLast)
            || (codePoint >= VariationSelectorSupplementFirst && codePoint <= VariationSelectorSupplementLast);
    }

    /// <summary>The characters an emoji sequence is built with besides its pictographs: the joiner, variation selectors and tag characters.</summary>
    internal static bool IsEmojiJoiner(int codePoint)
    {
        return codePoint == ZeroWidthJoiner || IsVariationSelector(codePoint) || IsTag(codePoint);
    }

    /// <summary>Tag characters, which emoji flag sequences such as the flag of Scotland end with.</summary>
    internal static bool IsTag(int codePoint)
    {
        return codePoint >= TagFirst && codePoint <= TagLast;
    }

    private static EditInvisibleKind ClassifyAscii(int codePoint)
    {
        return codePoint switch
        {
            Space => EditInvisibleKind.Space,
            Tab => EditInvisibleKind.Tab,
            _ => EditInvisibleKind.None,
        };
    }
}
