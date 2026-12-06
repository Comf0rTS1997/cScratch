using Windows.Foundation;

namespace cScratch.Editor;

/// <summary>A plain press inside the selection that is not yet known to be a click or the start of a drag.</summary>
internal sealed class CanvasEditorDragPress
{
    public bool IsPending { get; private set; }

    public uint PointerId { get; private set; }

    /// <summary>Where the pointer was pressed, on the drawing surface.</summary>
    public Point Origin { get; private set; }

    public void Begin(uint pointerId, Point origin)
    {
        IsPending = true;
        PointerId = pointerId;
        Origin = origin;
    }

    public bool Matches(uint pointerId)
    {
        return IsPending && PointerId == pointerId;
    }

    public void Clear()
    {
        IsPending = false;
    }
}
