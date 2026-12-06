using cScratch.Core.Editing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.Graphics;

namespace cScratch.Editor;

/// <summary>Connects the editor to its invisible input TextBox, which has the keyboard focus and receives typing, IME composition and the touch keyboard.</summary>
public sealed partial class CanvasEditor : ICanvasEditorTextTarget
{
    private const float CompositionUnderlineWidth = 1f;

    private CanvasEditorTextInput? textInput;

    int ICanvasEditorTextTarget.TextLength => document.Length;

    EditSelection ICanvasEditorTextTarget.Selection => Selection;

    bool ICanvasEditorTextTarget.IsEditingSuspended => IsEditingSuspended;

    void ICanvasEditorTextTarget.ApplyInputReplacement(int start, int length, string text, EditSelection selectionAfter)
    {
        RunApplyingInput(() => TypeReplace(start, length, text, EditCaret.FromSelection(selectionAfter)));
    }

    void ICanvasEditorTextTarget.RequestRedraw()
    {
        Surface.Invalidate();
    }

    void ICanvasEditorTextTarget.RequestPaste()
    {
        _ = GuardAsync(PasteClipboardAsync);
    }

    void ICanvasEditorTextTarget.RunGuarded(Action action)
    {
        Guard(action);
    }

    /// <summary>Puts the keyboard focus on the input text box, which is what makes the editor receive typing; false when it cannot take focus now.</summary>
    private bool FocusInput(FocusState state)
    {
        return InputSink.Focus(state);
    }

    private void StartTextInput()
    {
        if (textInput is not null)
        {
            return;
        }

        textInput = new CanvasEditorTextInput(InputSink, this);
        textInput.SetReadOnly(IsEditingSuspended);
    }

    private void StopTextInput()
    {
        textInput?.Dispose();
        textInput = null;
    }

    // Text from the input is applied without telling the input about it again, because it made the change itself.
    private void RunApplyingInput(Action action)
    {
        bool wasApplying = isApplyingInput;
        isApplyingInput = true;
        try
        {
            action();
        }
        finally
        {
            isApplyingInput = wasApplying;
        }
    }

    // The text box sits under the caret or the composition, so the IME candidate window and the touch keyboard suggestions open beside the text.
    private void PlaceInput()
    {
        EditLayoutPoint point = textInput?.CompositionRange is { } composition
            ? layoutMap.GetPoint(composition.Start, false)
            : layoutMap.GetPoint(caret.Position, caret.IsUpstream);
        double left = TextLeft - scrollX + point.X;
        double bottom = point.Y - scrollY + point.Height;
        Canvas.SetLeft(InputSink, Math.Clamp(left, 0, Math.Max(0, surfaceWidth - InputSink.Width)));
        Canvas.SetTop(InputSink, Math.Clamp(bottom - InputSink.Height, 0, Math.Max(0, surfaceHeight - InputSink.Height)));
    }

    private void DrawComposition(CanvasEditorFrame frame)
    {
        if (textInput?.CompositionRange is not { IsEmpty: false } composition)
        {
            return;
        }

        DrawUnderline(frame, composition, CompositionUnderlineWidth);
    }

    private static void DrawUnderline(CanvasEditorFrame frame, EditSelection range, float width)
    {
        foreach (Rect rect in frame.GetSpanRects(range.Start, range.End))
        {
            float y = (float)(rect.Bottom - width * 0.5);
            frame.Session.DrawLine((float)rect.Left, y, (float)rect.Right, y, frame.Colors.Body, width);
        }
    }

    /// <summary>Converts a rectangle of the drawing surface to physical screen pixels; empty when the window is not known yet.</summary>
    private Rect ToScreen(Rect surfaceRect)
    {
        if (XamlRoot?.ContentIsland is not { } island)
        {
            return default;
        }

        GeneralTransform toRoot = Surface.TransformToVisual(null);
        Point topLeft = toRoot.TransformPoint(new Point(surfaceRect.Left, surfaceRect.Top));
        Point bottomRight = toRoot.TransformPoint(new Point(surfaceRect.Right, surfaceRect.Bottom));
        PointInt32 first = island.CoordinateConverter.ConvertLocalToScreen(topLeft);
        PointInt32 second = island.CoordinateConverter.ConvertLocalToScreen(bottomRight);
        return new Rect(first.X, first.Y, second.X - first.X, second.Y - first.Y);
    }
}
