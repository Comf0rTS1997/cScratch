using cScratch.Core.Editing;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace cScratch.Editor;

/// <summary>Keeps selections as coloured marks: Ctrl+D, the Edit menu command and the Ctrl-drag gesture add them, and Escape or any plain caret move clears them.</summary>
public sealed partial class CanvasEditor
{
    partial void InitializeMarks()
    {
        DocumentChanged += OnMarkDocumentChanged;
        RegisterKeyHandler(HandleMarkKey);
        RegisterPointerPressedHandler(HandleMarkPointerPressed);
    }

    partial void DrawMarkLayer(CanvasEditorFrame frame)
    {
        CanvasEditorMarkPainter.Draw(frame, markSet.Marks);
    }

    private void MarkCurrentSelection()
    {
        MarkSpan(Selection);
    }

    private void MarkSpan(EditSelection span)
    {
        if (markSet.TryAdd(span))
        {
            OnMarksChanged();
        }
    }

    private void OnMarksChanged()
    {
        RaiseSelectionsChanged();
        Surface.Invalidate();
    }

    // Marks follow their text, so an edit that deletes all of a mark's text changes the selection count without anything being added or cleared.
    private void OnMarkDocumentChanged(object? sender, EditDocumentChangedEventArgs e)
    {
        Guard(() =>
        {
            if (markSet.MapThrough(e.Changes))
            {
                RaiseSelectionsChanged();
            }
        });
    }

    private bool HandleMarkKey(KeyRoutedEventArgs e, bool control, bool shift)
    {
        if (control && !shift && e.Key == VirtualKey.D)
        {
            MarkCurrentSelection();
            return true;
        }

        if (!control && e.Key == VirtualKey.Escape && markSet.Count > 0)
        {
            ClearMarks();
            return true;
        }

        return false;
    }
}
