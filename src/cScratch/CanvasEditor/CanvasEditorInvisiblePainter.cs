using cScratch.Core.Editing;
using Windows.Foundation;
using Windows.UI;

namespace cScratch.Editor;

/// <summary>Draws the marks for spaces, tabs, unusual spaces and invisible characters inside each character's own cell of the layout.</summary>
internal static class CanvasEditorInvisiblePainter
{
    private const int MaxMarksPerRow = 4000;
    private const double EdgeMargin = 64;
    private const float StrokeWidth = 1f;
    private const double DotDiameterRatio = 0.12;
    private const double MinDotDiameter = 1.5;
    private const double RingDiameterRatio = 0.4;
    private const double ArrowMarginRatio = 0.25;
    private const double ArrowHeadRatio = 0.5;
    private const double ArrowHeadHeightRatio = 0.8;
    private const double BoxWidthRatio = 0.35;
    private const double BoxHeightRatio = 0.75;
    private const double MinBoxWidth = 2;
    private const double Half = 0.5;

    public static void Draw(CanvasEditorFrame frame)
    {
        (double left, double right) = frame.GetVisibleRowRange(EdgeMargin);
        foreach (CanvasEditorRow row in frame.Rows)
        {
            DrawRow(frame, row, left, right);
        }
    }

    private static void DrawRow(CanvasEditorFrame frame, CanvasEditorRow row, double left, double right)
    {
        ReadOnlySpan<EditLayoutCluster> clusters = row.GetClusters();
        (int first, int last) = CanvasEditorClusterRange.FindVisible(clusters, left, right);
        if (last < first)
        {
            return;
        }

        int start = row.ParagraphStart + clusters[first].Start;
        int end = row.ParagraphStart + clusters[last].End;
        int sliceStart = Math.Max(0, start - EditInvisibleScanner.ClusterMargin);
        int sliceEnd = Math.Min(frame.Document.Length, end + EditInvisibleScanner.ClusterMargin);
        string slice = frame.Document.GetText(sliceStart, sliceEnd - sliceStart);
        foreach (EditInvisibleMark mark in EditInvisibleScanner.ScanSlice(slice, sliceStart, start, end, MaxMarksPerRow))
        {
            EditLayoutCluster cluster = clusters[CanvasEditorClusterRange.FindCluster(clusters, mark.Position - row.ParagraphStart)];
            DrawMark(frame, row, cluster, mark.Kind);
        }
    }

    private static void DrawMark(CanvasEditorFrame frame, CanvasEditorRow row, EditLayoutCluster cluster, EditInvisibleKind kind)
    {
        float left = (float)frame.ToSurfaceX(cluster.X);
        float centerY = (float)(row.Y + row.Height - frame.Measurer.LineHeight * Half);
        switch (kind)
        {
            case EditInvisibleKind.Space:
                DrawDot(frame, left, centerY, cluster.Width);
                break;
            case EditInvisibleKind.Tab:
                DrawArrow(frame, left, centerY, cluster.Width);
                break;
            case EditInvisibleKind.UnusualSpace:
                DrawRing(frame, left, centerY, cluster.Width);
                break;
            case EditInvisibleKind.Invisible:
                DrawBox(frame, left, row, centerY);
                break;
        }
    }

    private static void DrawDot(CanvasEditorFrame frame, float left, float centerY, double cellWidth)
    {
        double nominal = Math.Max(MinDotDiameter, frame.Measurer.FontSize * DotDiameterRatio);
        double diameter = EditInvisibleMarkSize.Fit(nominal, cellWidth);
        if (diameter > 0)
        {
            frame.Session.FillCircle(left + (float)(cellWidth * Half), centerY, (float)(diameter * Half), frame.Colors.InvisibleSpace);
        }
    }

    private static void DrawRing(CanvasEditorFrame frame, float left, float centerY, double cellWidth)
    {
        double diameter = EditInvisibleMarkSize.Fit(frame.Measurer.FontSize * RingDiameterRatio, cellWidth);
        if (diameter > 0)
        {
            frame.Session.DrawCircle(left + (float)(cellWidth * Half), centerY, (float)(diameter * Half), frame.Colors.InvisibleUnusual, StrokeWidth);
        }
    }

    private static void DrawArrow(CanvasEditorFrame frame, float left, float centerY, double cellWidth)
    {
        double space = frame.Measurer.SpaceWidth;
        EditInvisibleTabArrow arrow = EditInvisibleTabArrow.Fit(cellWidth, space * ArrowMarginRatio, space * ArrowHeadRatio);
        if (arrow.IsEmpty)
        {
            return;
        }

        Color color = frame.Colors.InvisibleSpace;
        float tip = left + (float)(arrow.LineStart + arrow.LineLength);
        float headHeight = (float)(arrow.HeadWidth * ArrowHeadHeightRatio);
        frame.Session.DrawLine(left + (float)arrow.LineStart, centerY, tip, centerY, color, StrokeWidth);
        frame.Session.DrawLine(tip, centerY, left + (float)arrow.HeadStart, centerY - headHeight, color, StrokeWidth);
        frame.Session.DrawLine(tip, centerY, left + (float)arrow.HeadStart, centerY + headHeight, color, StrokeWidth);
    }

    private static void DrawBox(CanvasEditorFrame frame, float left, CanvasEditorRow row, float centerY)
    {
        double width = Math.Max(MinBoxWidth, frame.Measurer.SpaceWidth * BoxWidthRatio);
        double height = frame.Measurer.LineHeight * BoxHeightRatio;
        Rect box = new(left - width * Half, centerY - height * Half, width, height);
        frame.Session.FillRectangle(box, frame.Colors.InvisibleCharBox);
        frame.Session.DrawRectangle(box, frame.Colors.InvisibleChar, StrokeWidth);
    }
}
