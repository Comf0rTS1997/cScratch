using System.Text;

namespace cScratch.Core.Tools.UnicodeEscapes;

/// <summary>Replaces every escape with its character in one pass, dropping only the whitespace that separates two escapes.</summary>
internal static class UnicodeEscapeParser
{
    public static UnicodeEscapeDecoding Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder builder = new(text.Length);
        int escapeCount = 0;
        bool afterEscape = false;
        int index = 0;
        while (index < text.Length)
        {
            // Whitespace straight after an escape is only skipped for now, because it is dropped only if another escape follows.
            int scanFrom = afterEscape ? SkipWhiteSpace(text, index) : index;
            if (UnicodeEscapeReader.TryRead(text, scanFrom, out UnicodeEscape escape))
            {
                builder.Append(new Rune(escape.CodePoint));
                escapeCount++;
                afterEscape = true;
                index = scanFrom + escape.Length;
                continue;
            }

            // No escape follows, so the skipped whitespace and the next character are plain text.
            int plainEnd = Math.Min(scanFrom + 1, text.Length);
            builder.Append(text, index, plainEnd - index);
            afterEscape = false;
            index = plainEnd;
        }

        return new UnicodeEscapeDecoding(builder.ToString(), escapeCount);
    }

    private static int SkipWhiteSpace(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }
}
