namespace cScratch.Core.Diff;

/// <summary>Pure helper that folds long unchanged runs into placeholders so the UI can toggle a compact view.</summary>
public static class TextDiffRowCollapser
{
    /// <summary>Context most diff viewers keep around each change.</summary>
    public const int DefaultContextLines = 3;

    // A placeholder takes a row itself, so hiding a single line would save nothing.
    private const int MinimumHiddenLines = 2;

    /// <summary>Keeps contextLines unchanged rows next to each change and replaces the rest of every unchanged run with one Collapsed row.</summary>
    public static IReadOnlyList<TextDiffRow> CollapseUnchanged(IReadOnlyList<TextDiffRow> rows, int contextLines)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(contextLines);

        List<TextDiffRow> collapsed = [];
        int index = 0;
        while (index < rows.Count)
        {
            if (rows[index].Kind != TextDiffRowKind.Unchanged)
            {
                collapsed.Add(rows[index]);
                index++;
                continue;
            }

            int runEnd = index;
            while (runEnd < rows.Count && rows[runEnd].Kind == TextDiffRowKind.Unchanged)
            {
                runEnd++;
            }

            AppendRun(rows, index, runEnd, contextLines, collapsed);
            index = runEnd;
        }

        return collapsed;
    }

    private static void AppendRun(IReadOnlyList<TextDiffRow> rows, int start, int end, int contextLines, List<TextDiffRow> collapsed)
    {
        int leading = start == 0 ? 0 : Math.Min(contextLines, end - start);
        int trailing = end == rows.Count ? 0 : Math.Min(contextLines, end - start - leading);
        int hidden = end - start - leading - trailing;
        if (hidden < MinimumHiddenLines)
        {
            AppendRange(rows, start, end, collapsed);
            return;
        }

        int firstHidden = start + leading;
        AppendRange(rows, start, firstHidden, collapsed);
        collapsed.Add(TextDiffRow.Collapsed(rows[firstHidden], firstHidden, hidden));
        AppendRange(rows, firstHidden + hidden, end, collapsed);
    }

    private static void AppendRange(IReadOnlyList<TextDiffRow> rows, int start, int end, List<TextDiffRow> collapsed)
    {
        for (int index = start; index < end; index++)
        {
            collapsed.Add(rows[index]);
        }
    }
}
