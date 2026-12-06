using cScratch.Core.Editing;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;
using Windows.UI;

namespace cScratch.Editor;

/// <summary>Everything one drawing pass knows: the rows in view, the colours and the mapping between the document and the surface.</summary>
internal sealed class CanvasEditorFrame
{
    public CanvasEditorFrame(
        CanvasDrawingSession session,
        IReadOnlyList<CanvasEditorRow> rows,
        CanvasEditorColors colors,
        CanvasEditorTextMeasurer measurer,
        EditDocument document,
        double width,
        double height,
        double gutterWidth,
        double textLeft,
        double scrollX,
        double scrollY)
    {
        Session = session;
        Rows = rows;
        Colors = colors;
        Measurer = measurer;
        Document = document;
        Width = width;
        Height = height;
        GutterWidth = gutterWidth;
        TextLeft = textLeft;
        ScrollX = scrollX;
        ScrollY = scrollY;
    }

    public CanvasDrawingSession Session { get; }

    /// <summary>The visible rows from top to bottom.</summary>
    public IReadOnlyList<CanvasEditorRow> Rows { get; }

    public CanvasEditorColors Colors { get; }

    public CanvasEditorTextMeasurer Measurer { get; }

    public EditDocument Document { get; }

    public double Width { get; }

    public double Height { get; }

    public double GutterWidth { get; }

    /// <summary>Surface x of the left edge of the text when it is not scrolled sideways.</summary>
    public double TextLeft { get; }

    public double ScrollX { get; }

    public double ScrollY { get; }

    /// <summary>The part of the surface that shows text; drawing is clipped to it.</summary>
    public Rect TextRegion => new(GutterWidth, 0, Math.Max(0, Width - GutterWidth), Height);

    /// <summary>Surface x of a position measured from the left edge of a row.</summary>
    public double ToSurfaceX(double rowX)
    {
        return TextLeft - ScrollX + rowX;
    }

    /// <summary>Row-local range that is on screen, widened by a margin so partly visible clusters are still drawn.</summary>
    public (double Left, double Right) GetVisibleRowRange(double margin)
    {
        return (ScrollX - margin, ScrollX + Width - TextLeft + margin);
    }

    public void FillSpan(int start, int end, Color color)
    {
        foreach (Rect rect in GetSpanRects(start, end))
        {
            Session.FillRectangle(rect, color);
        }
    }

    /// <summary>One rectangle per visible row the span touches; a span that includes a line feed extends over a space-wide cell after the line.</summary>
    public IEnumerable<Rect> GetSpanRects(int start, int end)
    {
        foreach (CanvasEditorRow row in Rows)
        {
            if (start >= row.EndWithLineBreak || end <= row.Start)
            {
                continue;
            }

            Rect? rect = GetRowRect(row, start, end);
            if (rect is { } found)
            {
                yield return found;
            }
        }
    }

    private Rect? GetRowRect(CanvasEditorRow row, int start, int end)
    {
        int from = Math.Max(start, row.Start) - row.ParagraphStart;
        int to = Math.Min(end, row.End) - row.ParagraphStart;
        double left = row.Layout.GetX(row.RowIndex, from);
        double right = row.Layout.GetX(row.RowIndex, to);
        if (row.IsLastRowOfParagraph && row.HasLineBreak && end > row.End)
        {
            right += Measurer.SpaceWidth;
        }

        if (right <= left)
        {
            return null;
        }

        return new Rect(ToSurfaceX(left), row.Y, right - left, row.Height);
    }
}
