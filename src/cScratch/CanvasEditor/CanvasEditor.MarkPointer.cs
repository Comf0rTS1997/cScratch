using cScratch.Core.Editing;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace cScratch.Editor;

/// <summary>The Ctrl-drag gesture: it keeps the current selection as a mark and starts a new selection that becomes the next mark when the drag ends.</summary>
public sealed partial class CanvasEditor
{
    private bool HandleMarkPointerPressed(PointerRoutedEventArgs e)
    {
        PointerPoint point = e.GetCurrentPoint(Surface);
        if (!point.Properties.IsLeftButtonPressed || !IsKeyDown(VirtualKey.Control))
        {
            return false;
        }

        BeginMarkGesture(e, HitTestSurface(point.Position));
        return true;
    }

    private void BeginMarkGesture(PointerRoutedEventArgs e, EditHitResult hit)
    {
        EditSelection previous = Selection;

        // Collapsing before marking keeps the previous selection from being counted twice, even for a moment.
        SetCaret(new EditCaret(hit.Position, hit.Position, hit.IsUpstream), false);
        MarkSpan(previous);
        BeginDrag(e, ExtendMarkGesture, CommitMarkGesture);
    }

    private void ExtendMarkGesture(EditHitResult hit)
    {
        SetCaret(caret.MoveTo(hit.Position, true, hit.IsUpstream), false);
    }

    // A drag that selected something becomes a mark and the live selection collapses, so it is not counted twice; a plain press adds nothing.
    private void CommitMarkGesture()
    {
        EditSelection selection = Selection;
        if (selection.IsEmpty)
        {
            return;
        }

        SetCaret(EditCaret.At(selection.End), false);
        MarkSpan(selection);
    }
}
