using cScratch.Core.Editing;
using cScratch.Core.Scripting;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;
using Microsoft.UI.Xaml;

namespace cScratch.Editor;

/// <summary>The part of IScratchEditorSurface that does not depend on marks, find highlights or images.</summary>
public sealed partial class CanvasEditor
{
    private const string FocusFailedMessage = "The editor could not take keyboard focus.";

    private int suspendCount;
    private bool isCaretMovedQueued;

    public event EventHandler? ZoomChanged;

    public event EventHandler? CaretMoved;

    /// <summary>Changes on every text change, typed or applied by code; never changes for formatting.</summary>
    public long TextVersion => document.Version;

    private bool IsEditingSuspended => suspendCount > 0;

    public ScriptInput CaptureInput()
    {
        EditSelection current = Selection;
        ScriptTextSpan[] selections = CaptureSelectionSpans(current)
            .Select(selection => new ScriptTextSpan(selection.Start, selection.Length))
            .ToArray();
        return new ScriptInput(document.GetText(), selections, current.Start);
    }

    /// <summary>Line and column count UTF-16 units from one; an image counts as one character.</summary>
    public ScratchEditorCaretInfo GetCaretInfo()
    {
        EditSelection selection = Selection;
        EditLineTable lines = document.Lines;
        int line = lines.GetLineOfPosition(selection.End);
        return new ScratchEditorCaretInfo(line + 1, selection.End - lines.GetLineStart(line) + 1, document.Length, selection.Length);
    }

    public void ApplyReplacements(IReadOnlyList<ScriptReplacement> replacements)
    {
        ArgumentNullException.ThrowIfNull(replacements);
        if (replacements.Count == 0)
        {
            return;
        }

        EditSelection current = Selection;
        string text = document.GetText();
        EditReplacementPlan plan = EditReplacementPlan.Create(text.Length, current.Start, CaptureSelectionSpans(current), replacements);
        ClearMarks();
        IReadOnlyList<EditChange> changes = EditChangeSet.FromReplacements(
            text,
            plan.Replacements.Select(replacement => (replacement.Span.Start, replacement.Span.Length, replacement.NewText)));
        ApplyProgrammatic(changes, plan.SelectionAfter);
    }

    public bool TryApplyReplacements(IReadOnlyList<ScriptReplacement> replacements, long expectedTextVersion)
    {
        ArgumentNullException.ThrowIfNull(replacements);
        if (document.Version != expectedTextVersion)
        {
            return false;
        }

        ApplyReplacements(replacements);
        return true;
    }

    public void ReplaceAll(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string normalized = EditLineBreaks.Normalize(text);
        ClearMarks();
        ApplyProgrammatic(EditChangeSet.Diff(document.GetText(), normalized), EditSelection.Caret(normalized.Length));
    }

    public IDisposable SuspendEditing()
    {
        RunOnUiThread(() => ChangeSuspendCount(1));
        return new ScratchEditorEditingSuspension(() => RunOnUiThread(() => ChangeSuspendCount(-1)));
    }

    public void FocusEditor()
    {
        if (!FocusInput(FocusState.Programmatic))
        {
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => Guard(RetryFocus));
        }
    }

    private void RetryFocus()
    {
        if (!FocusInput(FocusState.Programmatic))
        {
            throw new InvalidOperationException(FocusFailedMessage);
        }
    }

    private void ChangeSuspendCount(int delta)
    {
        suspendCount = Math.Max(0, suspendCount + delta);
        textInput?.SetReadOnly(IsEditingSuspended);
        ResetCaretBlink();
        Surface.Invalidate();
    }

    /// <summary>Queues one notification for any number of requests, so typing costs a single event per dispatcher turn.</summary>
    private void RequestCaretMoved()
    {
        if (isCaretMovedQueued)
        {
            return;
        }

        isCaretMovedQueued = true;
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => Guard(() =>
        {
            isCaretMovedQueued = false;
            CaretMoved?.Invoke(this, EventArgs.Empty);
        }));
    }
}
