using cScratch.Core.Editing;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace cScratch.Editor;

/// <summary>Keyboard commands: caret movement, deleting, undo, clipboard, zoom and the keys the editor leaves to the shell.</summary>
public sealed partial class CanvasEditor
{
    // VirtualKey has no named members for these OEM keys.
    private const VirtualKey EqualsKey = (VirtualKey)0xBB;
    private const VirtualKey MinusKey = (VirtualKey)0xBD;

    private void OnPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        Guard(() =>
        {
            if (TryHandleKey(e))
            {
                e.Handled = true;
            }
        });
    }

    private bool TryHandleKey(KeyRoutedEventArgs e)
    {
        // An IME owns the keys while it composes, and Alt combinations belong to menus and to AltGr characters.
        if (textInput?.IsComposing == true || IsKeyDown(VirtualKey.Menu))
        {
            return false;
        }

        bool control = IsKeyDown(VirtualKey.Control);
        bool shift = IsKeyDown(VirtualKey.Shift);
        if (RunKeyHandlers(e, control, shift) || TryHandleNavigation(e.Key, control, shift))
        {
            return true;
        }

        return control ? TryHandleCommand(e.Key, shift) : TryHandleEditKey(e.Key, shift);
    }

    private bool TryHandleNavigation(VirtualKey key, bool control, bool shift)
    {
        switch (key)
        {
            case VirtualKey.Left:
                MoveHorizontally(-1, control, shift);
                return true;
            case VirtualKey.Right:
                MoveHorizontally(1, control, shift);
                return true;
            case VirtualKey.Up:
                MoveVertically(-1, shift);
                return true;
            case VirtualKey.Down:
                MoveVertically(1, shift);
                return true;
            case VirtualKey.Home:
                MoveToEdge(true, control, shift);
                return true;
            case VirtualKey.End:
                MoveToEdge(false, control, shift);
                return true;
            case VirtualKey.PageUp:
                MoveByPage(-1, shift);
                return true;
            case VirtualKey.PageDown:
                MoveByPage(1, shift);
                return true;
            default:
                return false;
        }
    }

    private bool TryHandleCommand(VirtualKey key, bool shift)
    {
        switch (key)
        {
            case VirtualKey.A when !shift:
                SelectEverything();
                return true;
            case VirtualKey.Z when shift:
            case VirtualKey.Y when !shift:
                ApplyRedo();
                return true;
            case VirtualKey.Z:
                ApplyUndo();
                return true;
            case VirtualKey.C when !shift:
                TryCopySelection();
                return true;
            case VirtualKey.X when !shift:
                CutSelection();
                return true;
            case VirtualKey.V when !shift:
                _ = GuardAsync(PasteClipboardAsync);
                return true;
            case VirtualKey.Space:
            case VirtualKey.B:
                // The shell opens its command picker with these, so the editor leaves them alone.
                return false;
            default:
                return TryHandleZoomKey(key, shift) || TryHandleControlDelete(key);
        }
    }

    private bool TryHandleZoomKey(VirtualKey key, bool shift)
    {
        switch (key)
        {
            case EqualsKey:
                // Plus is Shift+Equals on most layouts, so this key zooms in with or without Shift.
                ZoomFactor = EditZoom.StepBy(zoomFactor, 1);
                return true;
            case VirtualKey.Add when !shift:
                ZoomFactor = EditZoom.StepBy(zoomFactor, 1);
                return true;
            case VirtualKey.Subtract when !shift:
            case MinusKey when !shift:
                ZoomFactor = EditZoom.StepBy(zoomFactor, -1);
                return true;
            case VirtualKey.Number0 when !shift:
            case VirtualKey.NumberPad0 when !shift:
                ZoomFactor = EditZoom.Default;
                return true;
            default:
                return false;
        }
    }

    private bool TryHandleControlDelete(VirtualKey key)
    {
        switch (key)
        {
            case VirtualKey.Back:
                DeleteBackward(true);
                return true;
            case VirtualKey.Delete:
                DeleteForward(true);
                return true;
            default:
                return false;
        }
    }

    private bool TryHandleEditKey(VirtualKey key, bool shift)
    {
        switch (key)
        {
            case VirtualKey.Back:
                DeleteBackward(false);
                return true;
            case VirtualKey.Delete:
                DeleteForward(false);
                return true;
            case VirtualKey.Enter:
                InsertLineBreak();
                return true;
            case VirtualKey.Tab when !shift:
                InsertTab();
                return true;
            default:
                return false;
        }
    }

    private void MoveHorizontally(int direction, bool byWord, bool extend)
    {
        if (!extend)
        {
            ClearMarksOnPlainMove();
        }

        EditCaret current = caret;
        if (!extend && !current.IsEmpty && !byWord)
        {
            SetCaret(EditCaret.At(direction < 0 ? current.Selection.Start : current.Selection.End), true);
            return;
        }

        int position = direction < 0
            ? (byWord ? EditMotion.PreviousWord(document, current.Position) : EditMotion.PreviousCluster(document, current.Position))
            : (byWord ? EditMotion.NextWord(document, current.Position) : EditMotion.NextCluster(document, current.Position));
        SetCaret(current.MoveTo(position, extend, false), true);
    }

    private void MoveVertically(int rows, bool extend)
    {
        if (!extend)
        {
            ClearMarksOnPlainMove();
        }

        double x = goalX ?? layoutMap.GetPoint(caret.Position, caret.IsUpstream).X;
        EditHitResult hit = layoutMap.MoveByRows(caret.Position, caret.IsUpstream, x, rows);
        SetCaret(caret.MoveTo(hit.Position, extend, hit.IsUpstream), true);
        goalX = x;
    }

    private void MoveToEdge(bool toStart, bool wholeDocument, bool extend)
    {
        if (!extend)
        {
            ClearMarksOnPlainMove();
        }

        if (wholeDocument)
        {
            SetCaret(caret.MoveTo(toStart ? 0 : document.Length, extend, false), true);
            return;
        }

        EditRowBounds bounds = layoutMap.GetRowBounds(caret.Position, caret.IsUpstream);
        SetCaret(caret.MoveTo(toStart ? bounds.Start : bounds.End, extend, !toStart && !bounds.IsLastRow), true);
    }

    private void MoveByPage(int direction, bool extend)
    {
        if (!extend)
        {
            ClearMarksOnPlainMove();
        }

        int rows = Math.Max(1, (int)(surfaceHeight / measurer.LineHeight) - 1);
        double x = goalX ?? layoutMap.GetPoint(caret.Position, caret.IsUpstream).X;
        EditHitResult hit = layoutMap.MoveByRows(caret.Position, caret.IsUpstream, x, direction * rows);
        ScrollBy(0, direction * rows * measurer.LineHeight);
        SetCaret(caret.MoveTo(hit.Position, extend, hit.IsUpstream), true);
        goalX = x;
    }

    // A caret move without Ctrl ends the marks, like a click does.
    private void ClearMarksOnPlainMove()
    {
        if (!IsKeyDown(VirtualKey.Control))
        {
            ClearMarks();
        }
    }
}
