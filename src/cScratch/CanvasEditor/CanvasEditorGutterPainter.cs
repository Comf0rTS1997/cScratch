using System.Globalization;
using Windows.Foundation;

namespace cScratch.Editor;

/// <summary>Draws the line-number column over the left edge of the surface.</summary>
internal static class CanvasEditorGutterPainter
{
    private const float SeparatorWidth = 1f;

    public static void Draw(CanvasEditorFrame frame, double rightPadding)
    {
        float width = (float)frame.GutterWidth;
        frame.Session.FillRectangle(0, 0, width, (float)frame.Height, frame.Colors.GutterBackground);
        frame.Session.FillRectangle(width - SeparatorWidth, 0, SeparatorWidth, (float)frame.Height, frame.Colors.GutterSeparator);
        double numberWidth = Math.Max(0, frame.GutterWidth - rightPadding);
        foreach (CanvasEditorRow row in frame.Rows)
        {
            if (!row.IsFirstRowOfParagraph)
            {
                continue;
            }

            double y = row.Y + row.Height - frame.Measurer.LineHeight;
            Rect bounds = new(0, y, numberWidth, frame.Measurer.LineHeight);
            frame.Session.DrawText((row.Paragraph + 1).ToString(CultureInfo.InvariantCulture), bounds, frame.Colors.GutterText, frame.Measurer.GutterFormat);
        }
    }
}
