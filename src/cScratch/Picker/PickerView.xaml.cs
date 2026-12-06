using System.Numerics;
using System.Windows.Input;
using cScratch.ViewModels;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;

namespace cScratch.Picker;

/// <summary>The command picker: an idle pill that grows into a search box with results in one surface, over a smoke layer; routes the picker keys to the view model and moves focus.</summary>
public sealed partial class PickerView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(PickerViewModel),
        typeof(PickerView),
        new PropertyMetadata(null, OnViewModelChanged));

    public static readonly DependencyProperty OpenCommandProperty = DependencyProperty.Register(
        nameof(OpenCommand),
        typeof(ICommand),
        typeof(PickerView),
        new PropertyMetadata(null));

    public static readonly DependencyProperty TitleBarHeightProperty = DependencyProperty.Register(
        nameof(TitleBarHeight),
        typeof(double),
        typeof(PickerView),
        new PropertyMetadata(0.0));

    // Same elevation WinUI gives flyouts.
    private const float SurfaceElevation = 32;
    private const int NextOffset = 1;
    private const int PreviousOffset = -1;
    private const string SpaceKeyName = "Space";
    private const string OpeningSpace = " ";

    private bool isOpeningGesture;

    public PickerView()
    {
        InitializeComponent();

        // ThemeShadow only renders onto receivers outside popups, and the overlay sits right behind the surface.
        OpenChrome.Translation = new Vector3(0, 0, SurfaceElevation);
        SurfaceShadow.Receivers.Add(Overlay);
        ResultsTransform.TranslateY = PickerMotion.ResultsSlideOffset;

        // Built once and reused, so repeated opens and closes never pile up held storyboards.
        openStoryboard = CreateOpenStoryboard();
        closeStoryboard = CreateCloseStoryboard();
        messageInStoryboard = CreateMessageStoryboard(true);
        messageOutStoryboard = CreateMessageStoryboard(false);
    }

    public PickerViewModel? ViewModel
    {
        get => (PickerViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    /// <summary>The guarded command that opens the picker, shared with the menu and the shortcut.</summary>
    public ICommand? OpenCommand
    {
        get => (ICommand?)GetValue(OpenCommandProperty);
        set => SetValue(OpenCommandProperty, value);
    }

    /// <summary>The window's title bar height, which the pill sits below to line up with the toolbar row.</summary>
    public double TitleBarHeight
    {
        get => (double)GetValue(TitleBarHeightProperty);
        set => SetValue(TitleBarHeightProperty, value);
    }

    private static void OnViewModelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        PickerView view = (PickerView)sender;
        if (args.OldValue is PickerViewModel oldViewModel)
        {
            oldViewModel.Opened -= view.OnPickerOpened;
            oldViewModel.PropertyChanged -= view.OnViewModelPropertyChanged;
            oldViewModel.Status.PropertyChanged -= view.OnStatusPropertyChanged;
        }

        if (args.NewValue is PickerViewModel newViewModel)
        {
            newViewModel.Opened += view.OnPickerOpened;
            newViewModel.PropertyChanged += view.OnViewModelPropertyChanged;
            newViewModel.Status.PropertyChanged += view.OnStatusPropertyChanged;
            view.UpdateMessageState();
        }
    }

    private static bool IsShiftDown()
    {
        return InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift).HasFlag(CoreVirtualKeyStates.Down);
    }

    private static bool Close(PickerViewModel viewModel)
    {
        viewModel.CloseCommand.Execute(null);
        return true;
    }

    private static bool RunSelected(PickerViewModel viewModel)
    {
        if (viewModel.SelectedEntry is null)
        {
            return false;
        }

        // Enter is swallowed even while another run blocks this one, so it never reaches the editor underneath.
        if (viewModel.RunSelectedCommand.CanExecute(null))
        {
            viewModel.RunSelectedCommand.Execute(null);
        }

        return true;
    }

    private static bool MoveSelection(PickerViewModel viewModel, bool fromSearchBox)
    {
        // Tab is always swallowed so it never moves focus back into the editor underneath.
        if (fromSearchBox)
        {
            viewModel.MoveSelection(IsShiftDown() ? PreviousOffset : NextOffset);
        }

        return true;
    }

    // x:Bind invokes page functions through the instance, so these cannot be static.
    private bool IsClosed(bool isOpen)
    {
        return !isOpen;
    }

    private string ToPillToolTip(string? message, string? promptToolTip)
    {
        return string.IsNullOrEmpty(message) ? promptToolTip ?? string.Empty : message;
    }

    private void OnPickerOpened(object? sender, EventArgs e)
    {
        isOpeningGesture = true;

        // Queued after input, so the shortcut's own character is handled and a closing menu has returned focus before the box takes it.
        if (!DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, FocusSearchBoxAfterOpen))
        {
            isOpeningGesture = false;
        }
    }

    private void FocusSearchBoxAfterOpen()
    {
        if (ViewModel is not { IsOpen: true })
        {
            isOpeningGesture = false;
            return;
        }

        SearchBox.Focus(FocusState.Programmatic);
        DiscardOpeningSpace();

        // Input already queued behind the focus change still belongs to the opening gesture.
        if (!DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, EndOpeningGesture))
        {
            isOpeningGesture = false;
        }
    }

    private void EndOpeningGesture()
    {
        isOpeningGesture = false;
    }

    private void OnSearchBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        DiscardOpeningSpace();
    }

    // Ctrl+Space can leak its space into the box when the character arrives after focus moved, so one lone space is dropped.
    private void DiscardOpeningSpace()
    {
        if (!isOpeningGesture || ViewModel is not { } viewModel || !string.Equals(viewModel.Shortcut.Key, SpaceKeyName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (SearchBox.Text == OpeningSpace)
        {
            SearchBox.Text = string.Empty;
        }
    }

    private void OnOverlayTapped(object sender, TappedRoutedEventArgs e)
    {
        ViewModel?.CloseCommand.Execute(null);
    }

    private void OnSurfacePreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (ViewModel is not { IsOpen: true } viewModel)
        {
            return;
        }

        bool fromSearchBox = ReferenceEquals(e.OriginalSource, SearchBox);
        e.Handled = e.Key switch
        {
            VirtualKey.Escape => Close(viewModel),
            VirtualKey.Enter => RunSelected(viewModel),
            VirtualKey.Tab => MoveSelection(viewModel, fromSearchBox),
            VirtualKey.Down => fromSearchBox && FocusList(viewModel),
            VirtualKey.Up => !fromSearchBox && FocusSearchBox(viewModel),
            _ => false
        };
    }

    private bool FocusList(PickerViewModel viewModel)
    {
        if (!viewModel.SelectFirst())
        {
            return false;
        }

        if (ResultsList.ContainerFromIndex(ResultsList.SelectedIndex) is Control selectedItem)
        {
            selectedItem.Focus(FocusState.Keyboard);
        }
        else
        {
            ResultsList.Focus(FocusState.Keyboard);
        }

        return true;
    }

    private bool FocusSearchBox(PickerViewModel viewModel)
    {
        if (viewModel.SelectedIndex != 0)
        {
            return false;
        }

        // The original table drops its selection when it loses focus, so the first result becomes the fallback again.
        viewModel.ClearSelection();
        SearchBox.Focus(FocusState.Keyboard);
        return true;
    }

    private void OnResultsSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ResultsList.SelectedItem is not { } selectedItem)
        {
            return;
        }

        ResultsList.ScrollIntoView(selectedItem);
    }

    // One click or tap runs the entry, so a first click never just selects the row.
    private void OnResultsItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not PickerEntry entry || ViewModel is not { } viewModel)
        {
            return;
        }

        if (!viewModel.RunCommand.CanExecute(entry))
        {
            return;
        }

        viewModel.RunCommand.Execute(entry);
    }
}
