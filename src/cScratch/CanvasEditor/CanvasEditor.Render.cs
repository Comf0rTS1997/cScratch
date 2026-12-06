using cScratch.Core.Editing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace cScratch.Editor;

public sealed partial class CanvasEditor
{
    private const float FullOpacity = 1f;
    private const string NonSolidSwatchMessage = "The editor colour '{0}' must be a solid colour brush so it can be drawn with.";
    private const int MarkColorCount = 6;

    private readonly List<CanvasEditorColorSpan> colorSpans = [];
    private bool isDrawFailureReported;

    private void OnSurfaceDraw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        if (isDrawFailureReported)
        {
            return;
        }

        try
        {
            DrawFrame(args.DrawingSession);
        }
        catch (Exception exception) when (!sender.Device.IsDeviceLost(exception.HResult))
        {
            // A lost device is left to Win2D to recover, and any other failure is reported once because drawing runs every frame.
            isDrawFailureReported = true;
            ReportFailure(DescribeFailure(nameof(DrawFrame), exception));
        }
    }

    private void DrawFrame(CanvasDrawingSession session)
    {
        if (surfaceWidth <= 0 || surfaceHeight <= 0)
        {
            return;
        }

        CanvasEditorFrame frame = BuildFrame(session, ReadColors());
        colorSpans.Clear();
        if (frame.Rows.Count > 0)
        {
            CollectColorSpans(frame.Rows[0].Start, frame.Rows[^1].EndWithLineBreak, colorSpans);
        }

        DrawTextRegion(frame);
        if (isLineNumberGutterEnabled)
        {
            CanvasEditorGutterPainter.Draw(frame, GutterPaddingRight * GutterScale);
        }

        if (IsExtentStale())
        {
            ScheduleExtentSync();
        }

        PlaceInput();
    }

    private void DrawTextRegion(CanvasEditorFrame frame)
    {
        using CanvasActiveLayer layer = frame.Session.CreateLayer(FullOpacity, frame.TextRegion);
        DrawMarkLayer(frame);
        DrawFindLayer(frame);
        if (!Selection.IsEmpty)
        {
            frame.FillSpan(Selection.Start, Selection.End, frame.Colors.SelectionBackground);
        }

        CanvasEditorTextPainter.Draw(frame, colorSpans, Selection);
        if (showInvisibles)
        {
            CanvasEditorInvisiblePainter.Draw(frame);
        }

        DrawObjectLayer(frame);
        DrawComposition(frame);
        DrawCaret(frame);
        DrawOverlayLayer(frame);
    }

    private CanvasEditorFrame BuildFrame(CanvasDrawingSession session, CanvasEditorColors colors)
    {
        MeasureVisibleParagraphs();
        List<CanvasEditorRow> rows = [];
        EditLineTable lines = document.Lines;
        int paragraph = layoutMap.FindParagraphAt(scrollY);
        int firstParagraph = paragraph;
        double top = layoutMap.GetParagraphTop(paragraph) - scrollY;
        bool isFirst = true;
        while (paragraph < layoutMap.ParagraphCount && top < surfaceHeight)
        {
            EditParagraphLayout layout = layoutMap.GetLayout(paragraph);
            int start = lines.GetLineStart(paragraph);
            bool hasLineBreak = paragraph < layoutMap.ParagraphCount - 1;
            int firstRow = isFirst ? layout.FindRowAtY(scrollY - layoutMap.GetParagraphTop(paragraph)) : 0;
            for (int row = firstRow; row < layout.RowCount; row++)
            {
                double rowTop = top + layout.GetRow(row).Top;
                if (rowTop >= surfaceHeight)
                {
                    break;
                }

                rows.Add(new CanvasEditorRow(paragraph, row, start, layout, rowTop, hasLineBreak));
            }

            top += layout.Height;
            paragraph++;
            isFirst = false;
        }

        layoutMap.Prune(firstParagraph, paragraph);
        return new CanvasEditorFrame(session, rows, colors, measurer, document, surfaceWidth, surfaceHeight, gutterWidth, TextLeft, scrollX, scrollY);
    }

    // Measuring a paragraph can change heights, so the paragraphs in view are measured first and the rows are placed afterwards.
    private void MeasureVisibleParagraphs()
    {
        int last = layoutMap.FindParagraphAt(scrollY + surfaceHeight);
        for (int paragraph = layoutMap.FindParagraphAt(scrollY); paragraph <= last && paragraph < layoutMap.ParagraphCount; paragraph++)
        {
            layoutMap.GetLayout(paragraph);
        }
    }

    private CanvasEditorColors ReadColors()
    {
        return new CanvasEditorColors(
            ReadColor(BodySwatch),
            ReadColor(SelectionSwatch),
            ReadColor(SelectionTextSwatch),
            ReadColor(GutterBackgroundSwatch),
            ReadColor(GutterTextSwatch),
            ReadColor(GutterSeparatorSwatch),
            ReadColor(AccentSwatch),
            ReadColor(FindMatchSwatch),
            ReadColor(FindCurrentSwatch),
            ReadColor(InvisibleSpaceSwatch),
            ReadColor(InvisibleUnusualSwatch),
            ReadColor(InvisibleCharSwatch),
            ReadColor(InvisibleCharBoxSwatch),
            ReadMarkColors());
    }

    private Color[] ReadMarkColors()
    {
        Border[] swatches = [Mark0Swatch, Mark1Swatch, Mark2Swatch, Mark3Swatch, Mark4Swatch, Mark5Swatch];
        Color[] colors = new Color[MarkColorCount];
        for (int index = 0; index < MarkColorCount; index++)
        {
            colors[index] = ReadColor(swatches[index]);
        }

        return colors;
    }

    private static Color ReadColor(Border swatch)
    {
        return swatch.Background is SolidColorBrush brush
            ? brush.Color
            : throw new InvalidOperationException(string.Format(System.Globalization.CultureInfo.InvariantCulture, NonSolidSwatchMessage, swatch.Name));
    }
}
