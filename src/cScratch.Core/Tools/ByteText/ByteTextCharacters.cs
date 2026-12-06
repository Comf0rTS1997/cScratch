using System.Text;

namespace cScratch.Core.Tools.ByteText;

/// <summary>Names characters in error messages by code point, because a lone mark or control character cannot be shown.</summary>
internal static class ByteTextCharacters
{
    /// <summary>Returns the code point, as a surrogate on its own when it does not belong to a pair.</summary>
    public static int CodePointAt(string text, int index)
    {
        return Rune.TryGetRuneAt(text, index, out Rune rune) ? rune.Value : text[index];
    }

    /// <summary>Quotes the character when a person can see it and always gives the code point for anything that is not plain ASCII.</summary>
    public static string Describe(int codePoint)
    {
        string label = $"U+{codePoint:X4}";
        if (!Rune.IsValid(codePoint))
        {
            return label;
        }

        Rune rune = new(codePoint);
        bool isVisible = Rune.IsLetterOrDigit(rune) || Rune.IsPunctuation(rune) || Rune.IsSymbol(rune);
        if (!isVisible)
        {
            return label;
        }

        return rune.IsAscii ? $"'{rune}'" : $"'{rune}' ({label})";
    }
}
