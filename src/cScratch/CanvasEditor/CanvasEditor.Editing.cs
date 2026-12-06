using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>Changes to the text and the caret: typing, deleting, undo and the commands that replace text as one undo step.</summary>
public sealed partial class CanvasEditor
{
    private const string LineFeedText = "\n";
    private const string TabText = "\t";

    private double? goalX;
    private bool isApplyingInput;

    /// <summary>Moves the caret and selection, tells the text service and the listeners, and optionally scrolls the caret into view.</summary>
    private void SetCaret(EditCaret next, bool ensureVisible)
    {
        EditCaret clamped = next.ClampTo(document.Length);
        goalX = null;
        if (clamped != caret)
        {
            caret = clamped;
            document.UpdateSelection(caret.Selection);
            if (!isApplyingInput)
            {
                textInput?.NotifySelectionChanged(caret.Selection);
            }

            OnSelectionStateChanged(!caret.IsEmpty);
            RequestCaretMoved();
            ResetCaretBlink();
            RaiseCaretChanged();
            Surface.Invalidate();
        }

        if (ensureVisible)
        {
            EnsureCaretVisible();
        }
    }

    /// <summary>Applies a user edit that replaces a range, which joins the typing burst of the undo history; ignored while editing is suspended.</summary>
    private void TypeReplace(int start, int length, string text, EditCaret after)
    {
        if (IsEditingSuspended)
        {
            return;
        }

        string inserted = EditObjectMarker.Strip(EditLineBreaks.Normalize(text));
        string removed = document.GetText(start, length);
        EditTextChange diff = EditTextDiff.Compute(removed, inserted);
        if (!diff.IsEmpty)
        {
            EditChange change = new(start + diff.Start, removed.Substring(diff.Start, diff.OldLength), inserted.Substring(diff.Start, diff.NewLength));
            document.RecordTyped(change, after.Selection);
        }

        SetCaret(after, true);
    }

    /// <summary>Applies changes made by code or by a command as one undo step and selects the result; allowed while editing is suspended.</summary>
    private void ApplyProgrammatic(IReadOnlyList<EditChange> changes, EditSelection selectionAfter)
    {
        document.ApplyProgrammatic(changes, selectionAfter);
        SetCaret(EditCaret.FromSelection(selectionAfter.ClampTo(document.Length)), true);
    }

    /// <summary>The change that replaces a range with text, narrowed to the characters that differ; none when nothing differs.</summary>
    private IReadOnlyList<EditChange> CreateReplacement(int start, int length, string replacement)
    {
        string removed = document.GetText(start, length);
        return EditChangeSet.Narrow(removed, 0, removed.Length, replacement)
            .Select(change => change with { Offset = start + change.Offset })
            .ToArray();
    }

    private void InsertAtSelection(string text)
    {
        string plain = EditObjectMarker.Strip(EditLineBreaks.Normalize(text));
        EditSelection selection = Selection;
        ApplyProgrammatic(CreateReplacement(selection.Start, selection.Length, plain), EditSelection.Caret(selection.Start + plain.Length));
    }

    private void DeleteSelection()
    {
        EditSelection selection = Selection;
        ApplyProgrammatic(CreateReplacement(selection.Start, selection.Length, string.Empty), EditSelection.Caret(selection.Start));
    }

    private void InsertLineBreak()
    {
        EditSelection selection = Selection;
        TypeReplace(selection.Start, selection.Length, LineFeedText, EditCaret.At(selection.Start + LineFeedText.Length));
    }

    private void InsertTab()
    {
        EditSelection selection = Selection;
        TypeReplace(selection.Start, selection.Length, TabText, EditCaret.At(selection.Start + TabText.Length));
    }

    /// <summary>Deletes the selection, or the character or word before the caret.</summary>
    private void DeleteBackward(bool byWord)
    {
        EditSelection selection = Selection;
        if (!selection.IsEmpty)
        {
            TypeReplace(selection.Start, selection.Length, string.Empty, EditCaret.At(selection.Start));
            return;
        }

        int start = byWord ? EditMotion.PreviousWord(document, selection.Start) : EditMotion.PreviousCluster(document, selection.Start);
        TypeReplace(start, selection.Start - start, string.Empty, EditCaret.At(start));
    }

    /// <summary>Deletes the selection, or the character or word after the caret.</summary>
    private void DeleteForward(bool byWord)
    {
        EditSelection selection = Selection;
        if (!selection.IsEmpty)
        {
            TypeReplace(selection.Start, selection.Length, string.Empty, EditCaret.At(selection.Start));
            return;
        }

        int end = byWord ? EditMotion.NextWord(document, selection.Start) : EditMotion.NextCluster(document, selection.Start);
        TypeReplace(selection.Start, end - selection.Start, string.Empty, EditCaret.At(selection.Start));
    }

    private void ApplyUndo()
    {
        if (!IsEditingSuspended)
        {
            Restore(document.Undo());
        }
    }

    private void ApplyRedo()
    {
        if (!IsEditingSuspended)
        {
            Restore(document.Redo());
        }
    }

    private void Restore(EditHistoryStep? step)
    {
        if (step is null)
        {
            return;
        }

        ClearMarks();
        SetCaret(EditCaret.FromSelection(step.Selection), true);
    }

    private void SelectEverything()
    {
        SetCaret(new EditCaret(0, document.Length, false), true);
    }

    private void OnDocumentChanged(object? sender, EditDocumentChangedEventArgs e)
    {
        isDrawFailureReported = false;
        if (UpdateGutterWidth() && isWordWrapEnabled)
        {
            ResetLayoutKeepingTop();
        }

        RaiseDocumentChanged(e);
        RequestCaretMoved();
        SyncScrollBars();
        Surface.Invalidate();
    }
}
