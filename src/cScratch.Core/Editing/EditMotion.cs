using System.Globalization;

namespace cScratch.Core.Editing;

/// <summary>Where the caret goes for one character or one word to the left or right, and which text a double or triple click selects.</summary>
public static class EditMotion
{
    /// <summary>Characters read before the caret to find the start of the grapheme cluster it follows; longer sequences do not exist.</summary>
    private const int ClusterLookBehind = 64;

    private const char LineFeed = '\n';

    public static int NextCluster(EditDocument document, int position)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (position >= document.Length)
        {
            return document.Length;
        }

        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(position);
        int column = position - lines.GetLineStart(line);
        if (column >= lines.GetLineLength(line))
        {
            return position + 1;
        }

        return position + GetNextClusterLength(document.GetLineText(line), column);
    }

    public static int PreviousCluster(EditDocument document, int position)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (position <= 0)
        {
            return 0;
        }

        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(position);
        int column = position - lines.GetLineStart(line);
        if (column == 0)
        {
            return position - 1;
        }

        return position - GetPreviousClusterLength(document.GetLineText(line), column);
    }

    /// <summary>Position of the start of the next word, the way Ctrl+Right moves; a line feed counts as a stop of its own.</summary>
    public static int NextWord(EditDocument document, int position)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (position >= document.Length)
        {
            return document.Length;
        }

        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(position);
        int lineStart = lines.GetLineStart(line);
        int column = position - lineStart;
        return column >= lines.GetLineLength(line) ? position + 1 : lineStart + NextWordColumn(document.GetLineText(line), column);
    }

    /// <summary>Position of the start of the word before the position, the way Ctrl+Left moves.</summary>
    public static int PreviousWord(EditDocument document, int position)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (position <= 0)
        {
            return 0;
        }

        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(position);
        int lineStart = lines.GetLineStart(line);
        int column = position - lineStart;
        return column == 0 ? position - 1 : lineStart + PreviousWordColumn(document.GetLineText(line), column);
    }

    /// <summary>The run of word characters, spaces or punctuation under the position, which a double click selects.</summary>
    public static EditSelection WordAt(EditDocument document, int position)
    {
        ArgumentNullException.ThrowIfNull(document);
        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(position);
        int lineStart = lines.GetLineStart(line);
        string text = document.GetLineText(line);
        if (text.Length == 0)
        {
            return EditSelection.Caret(lineStart);
        }

        (int start, int end) = GetRunAt(text, Math.Min(position - lineStart, text.Length - 1));
        return new EditSelection(lineStart + start, end - start);
    }

    /// <summary>The whole line with its line feed, which a triple click selects.</summary>
    public static EditSelection LineAt(EditDocument document, int position)
    {
        ArgumentNullException.ThrowIfNull(document);
        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(position);
        int start = lines.GetLineStart(line);
        return new EditSelection(start, lines.GetLineEnd(line) - start);
    }

    /// <summary>Column of the start of the next word in a line, or the line length when none follows.</summary>
    public static int NextWordColumn(string line, int column)
    {
        ArgumentNullException.ThrowIfNull(line);
        int index = Math.Clamp(column, 0, line.Length);
        if (index < line.Length && GetClass(line[index]) != CharacterClass.Whitespace)
        {
            index = SkipForward(line, index, GetClass(line[index]));
        }

        return SkipForward(line, index, CharacterClass.Whitespace);
    }

    /// <summary>Column of the start of the word before the column, or zero when none precedes it.</summary>
    public static int PreviousWordColumn(string line, int column)
    {
        ArgumentNullException.ThrowIfNull(line);
        int index = SkipBackward(line, Math.Clamp(column, 0, line.Length), CharacterClass.Whitespace);
        return index == 0 ? 0 : SkipBackward(line, index, GetClass(line[index - 1]));
    }

    /// <summary>Length in characters of the grapheme cluster that starts at the column.</summary>
    public static int GetNextClusterLength(string line, int column)
    {
        ArgumentNullException.ThrowIfNull(line);
        return column >= line.Length ? 0 : StringInfo.GetNextTextElementLength(line.AsSpan(column));
    }

    /// <summary>Length in characters of the grapheme cluster that ends at the column.</summary>
    public static int GetPreviousClusterLength(string line, int column)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (column <= 0)
        {
            return 0;
        }

        int index = Math.Max(0, column - ClusterLookBehind);
        if (index > 0 && char.IsLowSurrogate(line[index]))
        {
            index--;
        }

        int previous = index;
        while (index < column)
        {
            previous = index;
            index += StringInfo.GetNextTextElementLength(line.AsSpan(index));
        }

        return column - previous;
    }

    private static (int Start, int End) GetRunAt(string line, int index)
    {
        CharacterClass kind = GetClass(line[index]);
        return (SkipBackward(line, index, kind), SkipForward(line, index, kind));
    }

    private static int SkipForward(string line, int index, CharacterClass kind)
    {
        while (index < line.Length && GetClass(line[index]) == kind)
        {
            index++;
        }

        return index;
    }

    private static int SkipBackward(string line, int index, CharacterClass kind)
    {
        while (index > 0 && GetClass(line[index - 1]) == kind)
        {
            index--;
        }

        return index;
    }

    private static CharacterClass GetClass(char character)
    {
        if (char.IsWhiteSpace(character) && character != LineFeed)
        {
            return CharacterClass.Whitespace;
        }

        bool isWordCharacter = char.IsLetterOrDigit(character) || character == '_' || char.IsSurrogate(character) || IsCombining(character);
        return isWordCharacter ? CharacterClass.Word : CharacterClass.Punctuation;
    }

    private static bool IsCombining(char character)
    {
        UnicodeCategory category = char.GetUnicodeCategory(character);
        return category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;
    }

    private enum CharacterClass
    {
        Whitespace,
        Word,
        Punctuation,
    }
}
