using cScratch.Core.Editing;
using Windows.UI;

namespace cScratch.Editor;

/// <summary>Fills the background of every mark that is in view.</summary>
internal static class CanvasEditorMarkPainter
{
    public static void Draw(CanvasEditorFrame frame, IReadOnlyList<EditSelectionSplitMark> marks)
    {
        if (marks.Count == 0 || frame.Rows.Count == 0)
        {
            return;
        }

        int visibleStart = frame.Rows[0].Start;
        int visibleEnd = frame.Rows[^1].EndWithLineBreak;
        IReadOnlyList<Color> palette = frame.Colors.Marks;
        foreach (EditSelectionSplitMark mark in marks)
        {
            if (mark.Span.IsEmpty || mark.Span.End <= visibleStart || mark.Span.Start >= visibleEnd)
            {
                continue;
            }

            frame.FillSpan(mark.Span.Start, mark.Span.End, palette[mark.ColorIndex % palette.Count]);
        }
    }
}
