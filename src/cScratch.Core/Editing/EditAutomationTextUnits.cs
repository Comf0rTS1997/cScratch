namespace cScratch.Core.Editing;

/// <summary>Where characters and words begin and end inside one line of text.</summary>
public static class EditAutomationTextUnits
{
    /// <summary>Characters read before the column to find where the grapheme cluster that holds it starts.</summary>
    private const int ClusterLookBehind = 64;

    /// <summary>The grapheme cluster that holds the column, which must lie inside the text.</summary>
    public static (int Start, int End) ClusterAt(string text, int column)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, text.Length);
        int index = Math.Max(0, column - ClusterLookBehind);
        if (index > 0 && char.IsLowSurrogate(text[index]))
        {
            index--;
        }

        while (true)
        {
            int length = Math.Max(1, EditMotion.GetNextClusterLength(text, index));
            if (index + length > column)
            {
                return (index, index + length);
            }

            index += length;
        }
    }

    /// <summary>The word that holds the column with the spaces after it, the way a screen reader reads one; the column must lie inside the text.</summary>
    public static (int Start, int End) WordAt(string text, int column)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, text.Length);
        int end = EditMotion.NextWordColumn(text, column);
        return (EditMotion.PreviousWordColumn(text, end), end);
    }
}
