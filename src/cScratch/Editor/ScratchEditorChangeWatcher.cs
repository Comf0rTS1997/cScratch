using cScratch.Services;

namespace cScratch.Editor;

/// <summary>Reports that the selections, the selected text or the document text changed, once the editor has been quiet for a moment.</summary>
public sealed class ScratchEditorChangeWatcher
{
    private readonly IEditorHost editorHost;
    private readonly IOneShotTimer timer;
    private IScratchEditorSurface? surface;
    private TimeSpan settleDelay;
    private ChangeKey lastKey;

    public ScratchEditorChangeWatcher(IEditorHost editorHost, IOneShotTimer timer)
    {
        this.editorHost = editorHost;
        this.timer = timer;
        timer.Elapsed += OnTimerElapsed;
    }

    /// <summary>Raised on the UI thread after the editor settled, once Start has been called.</summary>
    public event EventHandler? Changed;

    /// <summary>Starts watching from the editor's current state; a burst of changes raises Changed once, after the delay passed without another.</summary>
    public void Start(TimeSpan delay)
    {
        if (surface is not null)
        {
            return;
        }

        settleDelay = delay;
        surface = editorHost.Surface;
        lastKey = CreateKey(surface);
        surface.SelectionsChanged += OnSelectionsChanged;
        surface.CaretMoved += OnCaretMoved;
    }

    public void Stop()
    {
        if (surface is null)
        {
            return;
        }

        timer.Stop();
        surface.SelectionsChanged -= OnSelectionsChanged;
        surface.CaretMoved -= OnCaretMoved;
        surface = null;
    }

    /// <summary>Takes the editor's current state as the baseline and drops a change that was still waiting to be reported.</summary>
    public void Rebase()
    {
        if (surface is null)
        {
            return;
        }

        timer.Stop();
        lastKey = CreateKey(surface);
    }

    /// <summary>Identifies what the watched things depend on from cheap editor properties, so a caret move that changes none of them costs nothing more.</summary>
    private static ChangeKey CreateKey(IScratchEditorSurface editor)
    {
        ScratchEditorCaretInfo caret = editor.GetCaretInfo();

        // Without a current selection the caret position says nothing about the selections; only an edit or a mark change does.
        return caret.SelectionLength > 0
            ? new ChangeKey(editor.SelectionCount, editor.TextVersion, caret.Line, caret.Column, caret.SelectionLength)
            : new ChangeKey(editor.SelectionCount, editor.TextVersion, 0, 0, 0);
    }

    private void OnSelectionsChanged(object? sender, EventArgs e)
    {
        if (surface is null)
        {
            return;
        }

        // Marks that were added or replaced can leave the cheap key as it was, so this event always counts.
        lastKey = CreateKey(surface);
        timer.Start(settleDelay);
    }

    private void OnCaretMoved(object? sender, EventArgs e)
    {
        if (surface is null)
        {
            return;
        }

        ChangeKey key = CreateKey(surface);
        if (key == lastKey)
        {
            return;
        }

        lastKey = key;
        timer.Start(settleDelay);
    }

    private void OnTimerElapsed(object? sender, EventArgs e)
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private readonly record struct ChangeKey(int SelectionCount, long TextVersion, int Line, int Column, int SelectionLength);
}
