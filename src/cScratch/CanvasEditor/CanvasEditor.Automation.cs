using cScratch.Core.Editing;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Windows.Foundation;
using Windows.Graphics;

namespace cScratch.Editor;

/// <summary>Accessibility: an automation peer with a text pattern, and the events that tell screen readers about changes.</summary>
public sealed partial class CanvasEditor : ICanvasEditorAutomationTarget
{
    private const string AutomationNoWindowMessage = "The editor is not in a window, so a screen point cannot be mapped to its text.";

    EditDocument ICanvasEditorAutomationTarget.Document => document;

    IEditAutomationRows ICanvasEditorAutomationTarget.Rows => new EditAutomationLayoutRows(layoutMap);

    EditCaret ICanvasEditorAutomationTarget.Caret => caret;

    bool ICanvasEditorAutomationTarget.IsEditingSuspended => IsEditingSuspended;

    bool ICanvasEditorAutomationTarget.HasFocus => isFocused;

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new CanvasEditorAutomationPeer(this);
    }

    EditAutomationRange? ICanvasEditorAutomationTarget.GetVisiblePositions()
    {
        if (surfaceHeight <= 0)
        {
            return null;
        }

        int first = layoutMap.HitTest(0, scrollY).Position;
        int last = layoutMap.HitTest(0, scrollY + Math.Max(0, surfaceHeight - 1)).Position;
        return new EditAutomationRange(first, last);
    }

    void ICanvasEditorAutomationTarget.SelectRange(EditAutomationRange range)
    {
        EditAutomationRange clamped = range.Clamp(document.Length);
        SetCaret(new EditCaret(clamped.Start, clamped.End, false), true);
    }

    void ICanvasEditorAutomationTarget.ScrollRangeIntoView(EditAutomationRange range, bool alignToTop)
    {
        if (surfaceHeight <= 0)
        {
            return;
        }

        EditAutomationRange clamped = range.Clamp(document.Length);
        EditLayoutPoint first = layoutMap.GetPoint(clamped.Start, false);
        EditLayoutPoint last = layoutMap.GetPoint(clamped.End, !clamped.IsEmpty);
        double visibleHeight = Math.Max(measurer.LineHeight, surfaceHeight - extraBottomPadding);
        double y = alignToTop ? first.Y : last.Y + last.Height - visibleHeight;
        SetScroll(GetScrollXToShow(first.X), y);
    }

    Rect[] ICanvasEditorAutomationTarget.GetScreenRects(EditAutomationRange[] pieces)
    {
        Rect textArea = new(TextLeft, 0, Math.Max(0, surfaceWidth - TextLeft), surfaceHeight);
        List<Rect> rectangles = new(pieces.Length);
        foreach (EditAutomationRange piece in pieces)
        {
            Rect visible = GetAutomationPieceRect(piece);
            visible.Intersect(textArea);
            Rect screen = visible.IsEmpty ? default : ToScreen(visible);
            if (screen != default)
            {
                rectangles.Add(screen);
            }
        }

        return rectangles.ToArray();
    }

    int ICanvasEditorAutomationTarget.GetPositionFromScreen(Point screenPoint)
    {
        if (XamlRoot?.ContentIsland is not { } island)
        {
            throw new ElementNotAvailableException(AutomationNoWindowMessage);
        }

        PointInt32 physical = new(ToAutomationPixel(screenPoint.X), ToAutomationPixel(screenPoint.Y));
        Point local = island.CoordinateConverter.ConvertScreenToLocal(physical);
        Point onSurface = Surface.TransformToVisual(null).Inverse.TransformPoint(local);
        double y = Math.Clamp(onSurface.Y, 0, Math.Max(0, surfaceHeight - 1));
        return HitTestSurface(new Point(onSurface.X, y)).Position;
    }

    partial void InitializeAutomation()
    {
        CanvasEditorAutomationEvents events = new(this, DispatcherQueue, Guard);
        DocumentChanged += (_, _) => events.NotifyTextChanged();
        CaretChanged += (_, _) => events.NotifySelectionChanged();
    }

    // The input text box that holds the keyboard focus is hidden from screen readers, so the editor announces the focus itself.
    private void NotifyAutomationFocus()
    {
        if (AutomationPeer.ListenerExists(AutomationEvents.AutomationFocusChanged))
        {
            FrameworkElementAutomationPeer.CreatePeerForElement(this)?.RaiseAutomationEvent(AutomationEvents.AutomationFocusChanged);
        }
    }

    private static int ToAutomationPixel(double value)
    {
        return (int)Math.Clamp(Math.Round(value), int.MinValue, int.MaxValue);
    }

    // A piece on one row is as wide as its text, and an empty one is as wide as the caret.
    private Rect GetAutomationPieceRect(EditAutomationRange piece)
    {
        EditLayoutPoint start = layoutMap.GetPoint(piece.Start, false);
        EditLayoutPoint end = layoutMap.GetPoint(piece.End, !piece.IsEmpty);
        double width = end.Y == start.Y ? Math.Max(MinimumCaretWidth, end.X - start.X) : MinimumCaretWidth;
        return new Rect(TextLeft - scrollX + start.X, start.Y - scrollY, width, start.Height);
    }
}
