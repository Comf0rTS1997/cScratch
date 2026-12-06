using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace cScratch.Workbench;

/// <summary>A thin vertical strip that shows the horizontal resize cursor and reports how far the pointer was dragged.</summary>
public sealed partial class WorkbenchResizeGrip : Grid
{
    private double pressX;
    private bool isDragging;

    public WorkbenchResizeGrip()
    {
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast);
        PointerPressed += OnPointerPressedHandler;
        PointerMoved += OnPointerMovedHandler;
        PointerReleased += OnPointerReleasedHandler;
        PointerCaptureLost += OnPointerCaptureLostHandler;
    }

    public event EventHandler? DragStarted;

    /// <summary>Raised with the distance in device-independent pixels the pointer moved right of where it was pressed.</summary>
    public event EventHandler<double>? DragDelta;

    public event EventHandler? DragCompleted;

    private static double PointerX(PointerRoutedEventArgs e)
    {
        // Relative to the window, because the strip itself moves while the panel is resized.
        return e.GetCurrentPoint(null).Position.X;
    }

    private void OnPointerPressedHandler(object sender, PointerRoutedEventArgs e)
    {
        // Only the primary button resizes; touch and pen contact report it as pressed too.
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || !CapturePointer(e.Pointer))
        {
            return;
        }

        isDragging = true;
        pressX = PointerX(e);
        e.Handled = true;
        DragStarted?.Invoke(this, EventArgs.Empty);
    }

    private void OnPointerMovedHandler(object sender, PointerRoutedEventArgs e)
    {
        if (!isDragging)
        {
            return;
        }

        e.Handled = true;
        DragDelta?.Invoke(this, PointerX(e) - pressX);
    }

    private void OnPointerReleasedHandler(object sender, PointerRoutedEventArgs e)
    {
        if (!isDragging)
        {
            return;
        }

        e.Handled = true;
        ReleasePointerCapture(e.Pointer);
    }

    private void OnPointerCaptureLostHandler(object sender, PointerRoutedEventArgs e)
    {
        if (!isDragging)
        {
            return;
        }

        isDragging = false;
        DragCompleted?.Invoke(this, EventArgs.Empty);
    }
}
