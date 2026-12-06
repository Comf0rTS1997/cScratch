using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>The thin caret that shows where a dragged text or image would land.</summary>
internal sealed class CanvasEditorDropIndicator
{
    private EditHitResult? target;

    public bool IsVisible => target is not null;

    /// <summary>Moves the indicator to the position, or hides it for null; true when that changes what is drawn.</summary>
    public bool Set(EditHitResult? next)
    {
        if (next == target)
        {
            return false;
        }

        target = next;
        return true;
    }

    public void Draw(CanvasEditorFrame frame, EditLayoutMap layoutMap, double width)
    {
        if (target is not { } hit)
        {
            return;
        }

        EditLayoutPoint point = layoutMap.GetPoint(hit.Position, hit.IsUpstream);
        float x = (float)frame.ToSurfaceX(point.X);
        float y = (float)(point.Y - frame.ScrollY + point.Height - frame.Measurer.LineHeight);
        frame.Session.FillRectangle(x, y, (float)width, (float)frame.Measurer.LineHeight, frame.Colors.Accent);
    }
}
