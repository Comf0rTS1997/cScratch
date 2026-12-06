using cScratch.Core.Editing;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace cScratch.Editor;

/// <summary>Pointer input: click to place the caret, drag to select, double click for a word, triple click for a line and Shift+click to extend.</summary>
public sealed partial class CanvasEditor
{
    private const int AutoScrollIntervalMilliseconds = 40;
    private const double AutoScrollEdgeBand = 24.0;
    private const double AutoScrollMaxStep = 36.0;

    /// <summary>Longest pause between two clicks that still count as a double or triple click, matching the Windows default.</summary>
    private const ulong MultiClickMicroseconds = 500_000;

    private const double MultiClickDistance = 4.0;
    private const int WordClickCount = 2;
    private const int LineClickCount = 3;

    private readonly DispatcherQueueTimer autoScrollTimer;
    private Action<EditHitResult>? dragMove;
    private Action? dragEnd;
    private Point lastDragPoint;
    private ulong lastClickTimestamp;
    private Point lastClickPoint;
    private int clickCount;

    /// <summary>True while a drag started by the editor or one of its features has the pointer.</summary>
    private bool IsDragging => dragMove is not null;

    /// <summary>Position under a point of the drawing surface.</summary>
    private EditHitResult HitTestSurface(Point point)
    {
        return layoutMap.HitTest(point.X - TextLeft + scrollX, point.Y + scrollY);
    }

    /// <summary>Captures the pointer and calls onMove with the position under it until it is released, scrolling when it nears an edge; onEnd runs once at the end.</summary>
    private void BeginDrag(PointerRoutedEventArgs e, Action<EditHitResult> onMove, Action onEnd)
    {
        EndDrag();
        dragMove = onMove;
        dragEnd = onEnd;
        lastDragPoint = e.GetCurrentPoint(Surface).Position;
        Surface.CapturePointer(e.Pointer);
        autoScrollTimer.Start();
    }

    private void EndDrag()
    {
        if (dragMove is null)
        {
            return;
        }

        Action? end = dragEnd;
        dragMove = null;
        dragEnd = null;
        autoScrollTimer.Stop();
        Surface.ReleasePointerCaptures();
        end?.Invoke();
    }

    private void OnSurfacePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        Guard(() =>
        {
            FocusInput(FocusState.Pointer);
            if (RunHandlers(pointerPressedHandlers, e))
            {
                e.Handled = true;
                return;
            }

            PointerPoint point = e.GetCurrentPoint(Surface);
            if (point.Properties.IsLeftButtonPressed)
            {
                BeginSelection(e, point);
                e.Handled = true;
            }
            else if (point.Properties.IsRightButtonPressed)
            {
                PlaceCaretForContextMenu(point.Position);
            }
        });
    }

    // A right click inside the selection keeps it, so a menu command can still act on it.
    private void PlaceCaretForContextMenu(Point point)
    {
        EditHitResult hit = HitTestSurface(point);
        EditSelection selection = Selection;
        if (selection.IsEmpty || hit.Position < selection.Start || hit.Position > selection.End)
        {
            SetCaret(new EditCaret(hit.Position, hit.Position, hit.IsUpstream), false);
        }
    }

    private void BeginSelection(PointerRoutedEventArgs e, PointerPoint point)
    {
        if (!IsKeyDown(Windows.System.VirtualKey.Control))
        {
            ClearMarks();
        }

        int count = CountClicks(point);
        EditHitResult hit = HitTestSurface(point.Position);
        if (count >= LineClickCount)
        {
            BeginRangeSelection(e, hit, EditMotion.LineAt);
        }
        else if (count == WordClickCount)
        {
            BeginRangeSelection(e, hit, EditMotion.WordAt);
        }
        else
        {
            BeginCharacterSelection(e, hit);
        }
    }

    private int CountClicks(PointerPoint point)
    {
        double distance = Math.Max(Math.Abs(point.Position.X - lastClickPoint.X), Math.Abs(point.Position.Y - lastClickPoint.Y));
        bool isRepeat = point.Timestamp - lastClickTimestamp <= MultiClickMicroseconds && distance <= MultiClickDistance;
        clickCount = isRepeat ? Math.Min(clickCount + 1, LineClickCount) : 1;
        lastClickTimestamp = point.Timestamp;
        lastClickPoint = point.Position;
        return clickCount;
    }

    private void BeginCharacterSelection(PointerRoutedEventArgs e, EditHitResult hit)
    {
        bool extend = IsKeyDown(Windows.System.VirtualKey.Shift);
        SetCaret(caret.MoveTo(hit.Position, extend, hit.IsUpstream), false);
        BeginDrag(e, next => SetCaret(caret.MoveTo(next.Position, true, next.IsUpstream), false), () => { });
    }

    private void BeginRangeSelection(PointerRoutedEventArgs e, EditHitResult hit, Func<EditDocument, int, EditSelection> unitAt)
    {
        EditSelection origin = unitAt(document, hit.Position);
        SetCaret(EditCaret.FromSelection(origin), false);
        BeginDrag(e, next => ExtendRangeSelection(origin, unitAt(document, next.Position)), () => { });
    }

    // Dragging after a double or triple click grows the selection by whole words or lines in either direction.
    private void ExtendRangeSelection(EditSelection origin, EditSelection unit)
    {
        EditCaret extended = unit.Start < origin.Start
            ? new EditCaret(origin.End, unit.Start, false)
            : new EditCaret(origin.Start, unit.End, false);
        SetCaret(extended, false);
    }

    private void OnSurfacePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        Guard(() =>
        {
            if (dragMove is null)
            {
                RunHandlers(pointerMovedHandlers, e);
                return;
            }

            lastDragPoint = e.GetCurrentPoint(Surface).Position;
            dragMove(HitTestSurface(lastDragPoint));
            e.Handled = true;
        });
    }

    private void OnSurfacePointerReleased(object sender, PointerRoutedEventArgs e)
    {
        Guard(() =>
        {
            bool handled = RunHandlers(pointerReleasedHandlers, e);
            EndDrag();
            e.Handled = handled || e.Handled;
        });
    }

    private void OnSurfacePointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        Guard(EndDrag);
    }

    private void OnSurfacePointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        Guard(EndDrag);
    }

    private void OnAutoScrollTick(DispatcherQueueTimer sender, object args)
    {
        Guard(() =>
        {
            if (dragMove is null)
            {
                autoScrollTimer.Stop();
                return;
            }

            double verticalStep = EditAutoScroll.GetStep(lastDragPoint.Y, surfaceHeight, AutoScrollEdgeBand, AutoScrollMaxStep);
            double horizontalStep = isWordWrapEnabled ? 0 : EditAutoScroll.GetStep(lastDragPoint.X, surfaceWidth, AutoScrollEdgeBand, AutoScrollMaxStep);
            if (verticalStep != 0 || horizontalStep != 0)
            {
                ScrollBy(horizontalStep, verticalStep);
                dragMove(HitTestSurface(lastDragPoint));
            }
        });
    }
}
