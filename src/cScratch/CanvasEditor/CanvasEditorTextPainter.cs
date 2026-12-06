using cScratch.Core.Editing;
using Microsoft.Graphics.Canvas.Text;
using Windows.UI;

namespace cScratch.Editor;

/// <summary>Draws the text of the visible rows, one layout per run between tabs and embedded objects.</summary>
internal static class CanvasEditorTextPainter
{
    /// <summary>Extra width drawn beyond each edge of the view, so a cluster that is partly visible is not cut off.</summary>
    private const double EdgeMargin = 64;

    public static void Draw(CanvasEditorFrame frame, IReadOnlyList<CanvasEditorColorSpan> colorSpans, EditSelection selection)
    {
        (double left, double right) = frame.GetVisibleRowRange(EdgeMargin);
        foreach (CanvasEditorRow row in frame.Rows)
        {
            DrawRow(frame, row, colorSpans, selection, left, right);
        }
    }

    private static void DrawRow(CanvasEditorFrame frame, CanvasEditorRow row, IReadOnlyList<CanvasEditorColorSpan> colorSpans, EditSelection selection, double left, double right)
    {
        ReadOnlySpan<EditLayoutCluster> clusters = row.GetClusters();
        (int first, int last) = CanvasEditorClusterRange.FindVisible(clusters, left, right);
        int runStart = -1;
        for (int index = first; index <= last; index++)
        {
            if (!IsTextCluster(clusters[index]))
            {
                DrawRun(frame, row, clusters, runStart, index - 1, colorSpans, selection);
                runStart = -1;
                continue;
            }

            if (runStart < 0)
            {
                runStart = index;
            }
        }

        DrawRun(frame, row, clusters, runStart, last, colorSpans, selection);
    }

    private static bool IsTextCluster(EditLayoutCluster cluster)
    {
        return cluster.Kind == EditLayoutClusterKind.Text && cluster.Height <= 0;
    }

    private static void DrawRun(CanvasEditorFrame frame, CanvasEditorRow row, ReadOnlySpan<EditLayoutCluster> clusters, int first, int last, IReadOnlyList<CanvasEditorColorSpan> colorSpans, EditSelection selection)
    {
        if (first < 0 || last < first)
        {
            return;
        }

        int start = row.ParagraphStart + clusters[first].Start;
        int length = clusters[last].End - clusters[first].Start;
        using CanvasTextLayout layout = frame.Measurer.CreateLayout(frame.Document.GetText(start, length));
        ApplyColors(layout, start, length, colorSpans, selection, frame.Colors);
        float x = (float)frame.ToSurfaceX(clusters[first].X);
        float y = (float)(row.Y + row.Height - frame.Measurer.LineHeight);
        frame.Session.DrawTextLayout(layout, x, y, frame.Colors.Body);
    }

    private static void ApplyColors(CanvasTextLayout layout, int start, int length, IReadOnlyList<CanvasEditorColorSpan> colorSpans, EditSelection selection, CanvasEditorColors colors)
    {
        int end = start + length;
        foreach (CanvasEditorColorSpan span in colorSpans)
        {
            if (span.End > start && span.Start < end)
            {
                Paint(layout, start, end, span.Start, span.End, span.Color);
            }
        }

        if (!selection.IsEmpty && selection.End > start && selection.Start < end)
        {
            Paint(layout, start, end, selection.Start, selection.End, colors.SelectionText);
        }
    }

    private static void Paint(CanvasTextLayout layout, int runStart, int runEnd, int from, int to, Color color)
    {
        int clampedFrom = Math.Max(from, runStart);
        int clampedTo = Math.Min(to, runEnd);
        layout.SetColor(clampedFrom - runStart, clampedTo - clampedFrom, color);
    }
}
