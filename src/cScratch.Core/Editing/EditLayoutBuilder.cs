namespace cScratch.Core.Editing;

/// <summary>Breaks one paragraph into rows and places its clusters, with tabs of a fixed width or ending at tab stops.</summary>
public static class EditLayoutBuilder
{
    private const char Tab = '\t';

    /// <summary>Keeps a tab that starts exactly on a stop from getting no width through rounding.</summary>
    private const double StopTolerance = 1e-6;

    public static EditParagraphLayout Build(IEditTextMeasurer measurer, string text, int documentOffset, EditLayoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(measurer);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(options);
        List<RawCluster> raw = Measure(measurer, text, documentOffset);
        if (raw.Count == 0)
        {
            return new EditParagraphLayout(0, [new EditLayoutRow(0, 0, 0, 0, 0, 0, measurer.LineHeight)], []);
        }

        EditLayoutCluster[] laid = new EditLayoutCluster[raw.Count];
        List<EditLayoutRow> rows = [];
        double top = 0;
        int first = 0;
        while (first < raw.Count)
        {
            int end = FindRowEnd(raw, first, measurer.SpaceWidth, options);
            EditLayoutRow row = PlaceRow(raw, first, end, top, measurer, options, laid);
            rows.Add(row);
            top += row.Height;
            first = end;
        }

        return new EditParagraphLayout(text.Length, [.. rows], laid);
    }

    /// <summary>Width of a tab that starts at x in its row.</summary>
    public static double GetTabWidth(double x, double spaceWidth, EditLayoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        double fixedWidth = options.TabWidth * spaceWidth;
        if (!options.AlignTabsToStops)
        {
            return fixedWidth;
        }

        double nextStop = (Math.Floor((x + StopTolerance) / fixedWidth) + 1) * fixedWidth;
        return nextStop - x;
    }

    private static List<RawCluster> Measure(IEditTextMeasurer measurer, string text, int documentOffset)
    {
        List<RawCluster> raw = [];
        List<EditTextCluster> measured = [];
        int segmentStart = 0;
        while (true)
        {
            int tab = text.IndexOf(Tab, segmentStart);
            int segmentEnd = tab < 0 ? text.Length : tab;
            if (segmentEnd > segmentStart)
            {
                measured.Clear();
                measurer.MeasureClusters(text, segmentStart, segmentEnd - segmentStart, documentOffset + segmentStart, measured);
                AddSegment(raw, measured, segmentStart, segmentEnd);
            }

            if (tab < 0)
            {
                return raw;
            }

            raw.Add(new RawCluster(tab, 1, 0, true, true, 0, true));
            segmentStart = tab + 1;
        }
    }

    private static void AddSegment(List<RawCluster> raw, List<EditTextCluster> measured, int segmentStart, int segmentEnd)
    {
        int start = segmentStart;
        foreach (EditTextCluster cluster in measured)
        {
            if (cluster.Length <= 0)
            {
                throw new InvalidOperationException("The measurer returned a cluster without characters.");
            }

            raw.Add(new RawCluster(start, cluster.Length, cluster.Width, cluster.CanBreakAfter, cluster.IsWhitespace, cluster.Height, false));
            start += cluster.Length;
        }

        if (start != segmentEnd)
        {
            throw new InvalidOperationException($"The measurer covered {start - segmentStart} of {segmentEnd - segmentStart} characters.");
        }
    }

    // Whitespace may hang past the wrap width, so a row never starts with the spaces that did not fit the one before.
    private static int FindRowEnd(List<RawCluster> raw, int first, double spaceWidth, EditLayoutOptions options)
    {
        double x = 0;
        int lastBreak = -1;
        for (int index = first; index < raw.Count; index++)
        {
            RawCluster cluster = raw[index];
            double width = GetWidth(cluster, x, spaceWidth, options);
            bool overflows = options.IsWrapping && index > first && !cluster.IsWhitespace && x + width > options.WrapWidth + EditLayoutOptions.WrapTolerance;
            if (overflows)
            {
                return lastBreak >= first ? lastBreak + 1 : index;
            }

            x += width;
            if (cluster.CanBreakAfter || cluster.IsWhitespace)
            {
                lastBreak = index;
            }
        }

        return raw.Count;
    }

    private static EditLayoutRow PlaceRow(List<RawCluster> raw, int first, int end, double top, IEditTextMeasurer measurer, EditLayoutOptions options, EditLayoutCluster[] laid)
    {
        double x = 0;
        double height = measurer.LineHeight;
        for (int index = first; index < end; index++)
        {
            RawCluster cluster = raw[index];
            double width = GetWidth(cluster, x, measurer.SpaceWidth, options);
            laid[index] = new EditLayoutCluster(cluster.Start, cluster.Length, x, width, cluster.IsTab ? EditLayoutClusterKind.Tab : EditLayoutClusterKind.Text, cluster.Height);
            x += width;
            height = Math.Max(height, cluster.Height);
        }

        return new EditLayoutRow(raw[first].Start, raw[end - 1].Start + raw[end - 1].Length, first, end - first, x, top, height);
    }

    private static double GetWidth(RawCluster cluster, double x, double spaceWidth, EditLayoutOptions options)
    {
        return cluster.IsTab ? GetTabWidth(x, spaceWidth, options) : cluster.Width;
    }

    private readonly record struct RawCluster(int Start, int Length, double Width, bool CanBreakAfter, bool IsWhitespace, double Height, bool IsTab);
}
