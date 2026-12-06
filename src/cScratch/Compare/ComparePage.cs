using System.ComponentModel;
using cScratch.Workbench;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;

namespace cScratch.Compare;

/// <summary>The comparison of the editor's selections, shown as a workbench page that follows them while it is visible.</summary>
public sealed class ComparePage : IWorkbenchPage
{
    private const string PageTitle = "Compare";

    // Segoe Fluent Icons "Switch".
    private const string PageGlyph = "\uE89A";

    private readonly CompareView view;
    private readonly CompareSelectionFollower follower;
    private readonly RelayCommand popOutCommand;

    public ComparePage(CompareViewModel viewModel, CompareSelectionFollower follower, Action<ComparePage> popOut)
    {
        ViewModel = viewModel;
        this.follower = follower;
        popOutCommand = new RelayCommand(() => popOut(this), () => !viewModel.NeedsMoreSelections);
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        view = new CompareView(viewModel) { PopOutCommand = popOutCommand };
    }

    public CompareViewModel ViewModel { get; }

    public string Title => PageTitle;

    public string Glyph => PageGlyph;

    public UIElement View => view;

    public void OnShown()
    {
        follower.Start();
        ViewModel.Resume();
    }

    public void OnClosed()
    {
        follower.Stop();
        ViewModel.Suspend();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CompareViewModel.NeedsMoreSelections))
        {
            popOutCommand.NotifyCanExecuteChanged();
        }
    }
}
