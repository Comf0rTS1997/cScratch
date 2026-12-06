using cScratch.Core.Editing;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;
using Windows.UI;

namespace cScratch.Editor;

/// <summary>Draws the images of the rows in view over the text, each in the rectangle its object cluster has, with an outline when it is selected.</summary>
internal sealed class CanvasEditorImagePainter
{
    private const float FullOpacity = 1f;
    private const float OutlineThickness = 2f;
    private const float PlaceholderBorderThickness = 1f;
    private const double Half = 0.5;

    /// <summary>Opacity of the selection colour over a selected image, 40 percent.</summary>
    private const byte SelectionTintAlpha = 102;

    private readonly CanvasEditorFrame frame;
    private readonly CanvasEditorImageBitmaps bitmaps;
    private readonly EditSelection selection;
    private readonly double rasterizationScale;

    public CanvasEditorImagePainter(CanvasEditorFrame frame, CanvasEditorImageBitmaps bitmaps, EditSelection selection, double rasterizationScale)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(bitmaps);
        this.frame = frame;
        this.bitmaps = bitmaps;
        this.selection = selection;
        this.rasterizationScale = rasterizationScale;
    }

    public void Draw(CanvasEditorImageCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (catalog.IsEmpty)
        {
            return;
        }

        bitmaps.BeginFrame();
        foreach (CanvasEditorRow row in frame.Rows)
        {
            DrawRow(catalog, row);
        }

        bitmaps.EndFrame();
    }

    private void DrawRow(CanvasEditorImageCatalog catalog, CanvasEditorRow row)
    {
        for (int ordinal = catalog.CountBefore(row.Start); ordinal < catalog.Count && catalog.GetPosition(ordinal) < row.End; ordinal++)
        {
            if (catalog.GetEntry(ordinal) is { } entry)
            {
                DrawImage(row, catalog.GetPosition(ordinal), entry);
            }
        }
    }

    private void DrawImage(CanvasEditorRow row, int position, CanvasEditorImageEntry entry)
    {
        ReadOnlySpan<EditLayoutCluster> clusters = row.GetClusters();
        int local = position - row.ParagraphStart;
        if (clusters.IsEmpty || !TryGetObjectCluster(clusters, local, out EditLayoutCluster cluster))
        {
            return;
        }

        Rect bounds = new(frame.ToSurfaceX(cluster.X), row.Y + row.Height - cluster.Height, cluster.Width, cluster.Height);
        Rect region = frame.TextRegion;
        if (bounds.Right <= region.Left || bounds.Left >= region.Right)
        {
            return;
        }

        DrawPicture(bounds, entry);
        if (position >= selection.Start && position < selection.End)
        {
            DrawSelected(bounds);
        }
    }

    // A marker without a size is laid out as an ordinary character, so there is nothing to draw for it.
    private static bool TryGetObjectCluster(ReadOnlySpan<EditLayoutCluster> clusters, int local, out EditLayoutCluster cluster)
    {
        cluster = clusters[CanvasEditorClusterRange.FindCluster(clusters, local)];
        return cluster.Start == local && cluster.Height > 0;
    }

    private void DrawPicture(Rect bounds, CanvasEditorImageEntry entry)
    {
        CanvasBitmap? bitmap = bitmaps.Get(entry, rasterizationScale);
        if (bitmap is null)
        {
            DrawPlaceholder(bounds);
            return;
        }

        frame.Session.DrawImage(bitmap, bounds, bitmap.Bounds, FullOpacity, CanvasImageInterpolation.HighQualityCubic);
    }

    private void DrawPlaceholder(Rect bounds)
    {
        frame.Session.FillRectangle(bounds, frame.Colors.GutterBackground);
        frame.Session.DrawRectangle(Deflate(bounds, PlaceholderBorderThickness), frame.Colors.GutterSeparator, PlaceholderBorderThickness);
    }

    private void DrawSelected(Rect bounds)
    {
        Color background = frame.Colors.SelectionBackground;
        frame.Session.FillRectangle(bounds, Color.FromArgb(SelectionTintAlpha, background.R, background.G, background.B));
        frame.Session.DrawRectangle(Deflate(bounds, OutlineThickness), frame.Colors.Accent, OutlineThickness);
    }

    // A stroke is centred on the edge of its rectangle, so the rectangle moves in by half the thickness to keep the stroke inside the picture.
    private static Rect Deflate(Rect bounds, float thickness)
    {
        double inset = thickness * Half;
        return new Rect(bounds.X + inset, bounds.Y + inset, Math.Max(0, bounds.Width - thickness), Math.Max(0, bounds.Height - thickness));
    }
}
