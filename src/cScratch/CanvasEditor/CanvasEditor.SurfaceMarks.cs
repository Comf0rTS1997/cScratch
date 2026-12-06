using cScratch.Core.Editing;
using cScratch.Services;

namespace cScratch.Editor;

/// <summary>The coloured selection marks as the editor surface exposes them: the counts, the captured selections and the change notifications.</summary>
public sealed partial class CanvasEditor
{
    private readonly EditMarkSet markSet = new(ScratchEditorSelection.ColorCount);
    private bool hasCurrentSelection;

    public event EventHandler? SelectionsChanged;

    public event EventHandler? CompareRequested;

    /// <summary>Number of marks plus one when the current selection is non-empty.</summary>
    public int SelectionCount => markSet.Count + (Selection.IsEmpty ? 0 : 1);

    /// <summary>Returns marks plus the current non-empty selection in creation order, each with its colour index.</summary>
    public IReadOnlyList<ScratchEditorSelection> CaptureSelections()
    {
        return CanvasEditorMarkCapture.Capture(document, markSet, Selection);
    }

    void IEditorEditActions.AddSelection()
    {
        Guard(MarkCurrentSelection);
    }

    /// <summary>All marks and the current selection, sorted ascending with overlaps merged.</summary>
    private IReadOnlyList<EditSelection> CaptureSelectionSpans(EditSelection current)
    {
        int length = document.Length;
        return EditSelectionSet.Merge(markSet.Marks.Select(mark => mark.Span.ClampTo(length)).Append(current));
    }

    private void ClearMarks()
    {
        if (markSet.Clear())
        {
            OnMarksChanged();
        }
    }

    /// <summary>Called whenever the caret or selection changes, with whether the current selection is not empty.</summary>
    private void OnSelectionStateChanged(bool isNonEmpty)
    {
        if (isNonEmpty == hasCurrentSelection)
        {
            return;
        }

        hasCurrentSelection = isNonEmpty;
        RaiseSelectionsChanged();
    }

    private void RaiseSelectionsChanged()
    {
        SelectionsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RaiseCompareRequested()
    {
        CompareRequested?.Invoke(this, EventArgs.Empty);
    }
}
