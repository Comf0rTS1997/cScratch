namespace cScratch.Core.Editing;

/// <summary>The character that stands for an embedded object such as an inline image; every object takes exactly one position.</summary>
public static class EditObjectMarker
{
    public const char Character = '\uFFFC';

    public static bool Contains(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Contains(Character);
    }

    public static int Count(ReadOnlySpan<char> text)
    {
        return text.Count(Character);
    }

    /// <summary>Removes every marker, so text meant for the clipboard or typed into the document never holds one.</summary>
    public static string Strip(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Contains(Character) ? text.Replace(Character.ToString(), string.Empty, StringComparison.Ordinal) : text;
    }

    /// <summary>Indexes of the markers in the text, ascending.</summary>
    public static IReadOnlyList<int> IndexesIn(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<int> indexes = [];
        for (int index = text.IndexOf(Character); index >= 0; index = text.IndexOf(Character, index + 1))
        {
            indexes.Add(index);
        }

        return indexes;
    }
}
