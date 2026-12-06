using cScratch.Editor;
using cScratch.Services;

namespace cScratch.Compare;

/// <summary>Keeps a compare view model on the editor's selections while it is started, however many there are.</summary>
public sealed class CompareSelectionFollower
{
    private static readonly TimeSpan SelectionSettleDelay = TimeSpan.FromMilliseconds(150);

    private readonly CompareViewModel viewModel;
    private readonly IEditorHost editorHost;
    private readonly ScratchEditorChangeWatcher watcher;

    public CompareSelectionFollower(CompareViewModel viewModel, IEditorHost editorHost, ScratchEditorChangeWatcher watcher)
    {
        this.viewModel = viewModel;
        this.editorHost = editorHost;
        this.watcher = watcher;
        watcher.Changed += OnEditorChanged;
    }

    /// <summary>Takes over the selections as they are now and follows them from here on.</summary>
    public void Start()
    {
        watcher.Start(SelectionSettleDelay);
        Refresh();
    }

    public void Stop()
    {
        watcher.Stop();
    }

    private void Refresh()
    {
        IReadOnlyList<ScratchEditorSelection> selections = editorHost.Surface.CaptureSelections();
        viewModel.UpdateSelections(selections.Select(selection => new CompareSelectionSnapshot(selection.Text, selection.ColorIndex)).ToArray());
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        Refresh();
    }
}
