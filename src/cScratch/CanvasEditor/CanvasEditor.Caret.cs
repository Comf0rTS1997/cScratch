using cScratch.Core.Editing;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Windows.UI.ViewManagement;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace cScratch.Editor;

/// <summary>The caret: drawn by the editor in the system caret width and blinking at the system rate.</summary>
public sealed partial class CanvasEditor
{
    private const double MinimumCaretWidth = 1.0;

    private readonly UISettings uiSettings = new();
    private readonly DispatcherQueueTimer caretBlinkTimer;
    private bool isCaretOn = true;
    private double caretWidth = MinimumCaretWidth;

    private bool IsCaretShown => isFocused && !IsEditingSuspended && caret.IsEmpty && isCaretOn;

    private void DrawCaret(CanvasEditorFrame frame)
    {
        if (!IsCaretShown)
        {
            return;
        }

        EditLayoutPoint point = layoutMap.GetPoint(caret.Position, caret.IsUpstream);
        float x = (float)frame.ToSurfaceX(point.X);
        float y = (float)(point.Y - scrollY + point.Height - measurer.LineHeight);
        frame.Session.FillRectangle(x, y, (float)caretWidth, (float)measurer.LineHeight, frame.Colors.Body);
    }

    /// <summary>Shows the caret solid and starts blinking unless the user turned it off in Windows or switched animations off.</summary>
    private void ResetCaretBlink()
    {
        isCaretOn = true;
        caretWidth = Math.Max(MinimumCaretWidth, ScratchEditorCaretMetrics.GetWidthInPixels() / GetRasterizationScale());
        caretBlinkTimer.Stop();
        Surface.Invalidate();
        TimeSpan? interval = ScratchEditorCaretMetrics.GetBlinkInterval();
        if (!isFocused || interval is null || !uiSettings.AnimationsEnabled)
        {
            return;
        }

        caretBlinkTimer.Interval = interval.Value;
        caretBlinkTimer.Start();
    }

    private void OnCaretBlinkTick(DispatcherQueueTimer sender, object args)
    {
        Guard(() =>
        {
            // The control keeps its focus when the window is deactivated, so the caret hides itself while another window is in front.
            isCaretOn = IsHostWindowForeground() && !isCaretOn;
            Surface.Invalidate();
        });
    }

    private double GetRasterizationScale()
    {
        return XamlRoot is { } root && root.RasterizationScale > 0 ? root.RasterizationScale : 1.0;
    }

    private bool IsHostWindowForeground()
    {
        if (XamlRoot?.ContentIslandEnvironment is not { } environment)
        {
            return true;
        }

        IntPtr window = Win32Interop.GetWindowFromWindowId(environment.AppWindowId);
        return window == IntPtr.Zero || ScratchEditorCaretMetrics.IsForegroundWindow(window);
    }
}
