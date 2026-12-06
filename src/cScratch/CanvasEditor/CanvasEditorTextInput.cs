using cScratch.Core.Editing;
using Microsoft.UI.Xaml.Controls;

namespace cScratch.Editor;

/// <summary>Takes typing, IME composition and touch keyboard text from the invisible input TextBox and applies it to the editor.</summary>
internal sealed class CanvasEditorTextInput : IDisposable
{
    private readonly TextBox sink;
    private readonly ICanvasEditorTextTarget target;
    private readonly EditInputSession session = new();
    private bool isClearQueued;

    public CanvasEditorTextInput(TextBox sink, ICanvasEditorTextTarget target)
    {
        ArgumentNullException.ThrowIfNull(sink);
        ArgumentNullException.ThrowIfNull(target);
        this.sink = sink;
        this.target = target;
        sink.TextChanging += OnTextChanging;
        sink.TextCompositionStarted += OnCompositionStarted;
        sink.TextCompositionChanged += OnCompositionChanged;
        sink.TextCompositionEnded += OnCompositionEnded;
        sink.Paste += OnPaste;
    }

    /// <summary>True while an IME holds uncommitted text, which the editor shows in the document.</summary>
    public bool IsComposing => session.IsComposing;

    /// <summary>The characters of the document the IME is composing.</summary>
    public EditSelection? CompositionRange => session.CompositionRange;

    public void SetReadOnly(bool isReadOnly)
    {
        sink.IsReadOnly = isReadOnly;
    }

    /// <summary>The composition ends with what it shows when the keyboard focus leaves, like Windows ends it.</summary>
    public void FocusLeave()
    {
        if (session.IsComposing)
        {
            CommitComposition();
        }
    }

    /// <summary>Called when something other than the input moved the selection; a composition cannot go on elsewhere.</summary>
    public void NotifySelectionChanged(EditSelection selection)
    {
        if (session.KeepsComposition(selection))
        {
            return;
        }

        // Emptying the text box is what makes Windows end the composition.
        session.Reset(string.Empty);
        sink.Text = string.Empty;
    }

    public void Dispose()
    {
        sink.TextChanging -= OnTextChanging;
        sink.TextCompositionStarted -= OnCompositionStarted;
        sink.TextCompositionChanged -= OnCompositionChanged;
        sink.TextCompositionEnded -= OnCompositionEnded;
        sink.Paste -= OnPaste;
    }

    private void OnTextChanging(TextBox sender, TextBoxTextChangingEventArgs args)
    {
        if (args.IsContentChanging)
        {
            target.RunGuarded(ApplySinkText);
        }
    }

    private void OnCompositionStarted(TextBox sender, TextCompositionStartedEventArgs args)
    {
        target.RunGuarded(() =>
        {
            if (!IsBlocked())
            {
                session.BeginComposition(target.Selection);
            }
        });
    }

    private void OnCompositionChanged(TextBox sender, TextCompositionChangedEventArgs args)
    {
        target.RunGuarded(ApplySinkText);
    }

    private void OnCompositionEnded(TextBox sender, TextCompositionEndedEventArgs args)
    {
        target.RunGuarded(() =>
        {
            if (!IsBlocked())
            {
                CommitComposition();
            }
        });
    }

    // Pasting into the text box would arrive as typed text, so the editor pastes instead.
    private void OnPaste(object sender, TextControlPasteEventArgs args)
    {
        args.Handled = true;
        target.RequestPaste();
    }

    private void ApplySinkText()
    {
        if (IsBlocked())
        {
            return;
        }

        ApplyEdit(session.OnTextChanged(sink.Text, target.Selection));
        ScheduleClear();
    }

    private void CommitComposition()
    {
        ApplyEdit(session.EndComposition(sink.Text));
        target.RequestRedraw();
        ScheduleClear();
    }

    private void ApplyEdit(EditInputEdit? edit)
    {
        if (edit is not { } change)
        {
            return;
        }

        EditInputEdit inRange = change.ClampTo(target.TextLength);
        target.ApplyInputReplacement(inRange.Start, inRange.Length, inRange.Text, EditSelection.Caret(inRange.CaretAfter));
    }

    // While editing is suspended nothing may reach the document, and the text the sink received is dropped.
    private bool IsBlocked()
    {
        if (!target.IsEditingSuspended)
        {
            return false;
        }

        session.Reset(sink.Text);
        ScheduleClear();
        return true;
    }

    // Emptying the text box inside its own change event would disturb Windows, so it waits for the dispatcher.
    private void ScheduleClear()
    {
        if (isClearQueued || !session.IsSinkDirty)
        {
            return;
        }

        isClearQueued = true;
        if (!sink.DispatcherQueue.TryEnqueue(() => target.RunGuarded(ClearSink)))
        {
            isClearQueued = false;
        }
    }

    private void ClearSink()
    {
        isClearQueued = false;
        if (!session.IsSinkDirty)
        {
            return;
        }

        sink.Text = string.Empty;
        session.Reset(sink.Text);
    }
}
