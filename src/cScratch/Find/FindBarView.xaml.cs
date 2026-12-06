using System.ComponentModel;
using cScratch.Picker;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.System;
using Windows.UI.Core;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;

namespace cScratch.Find;

/// <summary>The floating find bar: rises over the bottom centre of the editor, and routes Enter and Escape to the view model.</summary>
public sealed partial class FindBarView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(FindBarViewModel),
        typeof(FindBarView),
        new PropertyMetadata(null, OnViewModelChanged));

    // Metric keys in ScratchMetrics.xaml that the editor padding is worked out from.
    private const string BarHeightKey = "ScratchFindBarHeight";
    private const string BarMarginKey = "ScratchFindBarMargin";

    private const double HiddenOpacity = 0;
    private const double ShownOpacity = 1;
    private const double RestingOffset = 0;

    private readonly Storyboard openStoryboard;
    private readonly Storyboard closeStoryboard;
    private Storyboard? activeStoryboard;

    public FindBarView()
    {
        InitializeComponent();
        BarTransform.TranslateY = PickerMotion.FloatSlideOffset;

        // Built once and reused, so repeated opens and closes never pile up held storyboards.
        openStoryboard = CreateStoryboard(ShownOpacity, RestingOffset, PickerMotion.FloatIn);
        closeStoryboard = CreateStoryboard(HiddenOpacity, PickerMotion.FloatSlideOffset, PickerMotion.FloatOut);
        closeStoryboard.Completed += OnCloseStoryboardCompleted;
    }

    public FindBarViewModel? ViewModel
    {
        get => (FindBarViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private static void OnViewModelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        FindBarView view = (FindBarView)sender;
        if (args.OldValue is FindBarViewModel oldViewModel)
        {
            oldViewModel.Opened -= view.OnFindOpened;
            oldViewModel.PropertyChanged -= view.OnViewModelPropertyChanged;
        }

        if (args.NewValue is FindBarViewModel newViewModel)
        {
            newViewModel.Opened += view.OnFindOpened;
            newViewModel.PropertyChanged += view.OnViewModelPropertyChanged;

            // The bar's own metrics decide how far the editor text has to stay clear of it.
            newViewModel.EditorBottomPadding = ReadEditorBottomPadding();
        }
    }

    private static double ReadEditorBottomPadding()
    {
        double height = (double)Application.Current.Resources[BarHeightKey];
        Thickness margin = (Thickness)Application.Current.Resources[BarMarginKey];
        return height + margin.Top + margin.Bottom;
    }

    private static bool IsShiftDown()
    {
        return InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift).HasFlag(CoreVirtualKeyStates.Down);
    }

    private static bool Step(FindBarViewModel viewModel, bool backwards)
    {
        System.Windows.Input.ICommand command = backwards ? viewModel.PreviousCommand : viewModel.NextCommand;
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }

        // Enter is swallowed even without results, so it never types into anything behind the bar.
        return true;
    }

    private Storyboard CreateStoryboard(double opacity, double offset, PickerMotionStep step)
    {
        Storyboard storyboard = new();
        PickerMotion.Animate(storyboard, BarRoot, PickerMotion.OpacityProperty, opacity, step, false);
        PickerMotion.Animate(storyboard, BarTransform, PickerMotion.TranslateYProperty, offset, step, false);
        return storyboard;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(FindBarViewModel.IsOpen) || ViewModel is not { } viewModel)
        {
            return;
        }

        if (viewModel.IsOpen)
        {
            Visibility = Visibility.Visible;
            Play(openStoryboard);
            return;
        }

        Play(closeStoryboard);
    }

    // Finishing the interrupted animation first keeps its end state from landing after the opposite one has started.
    private void Play(Storyboard next)
    {
        activeStoryboard?.SkipToFill();
        activeStoryboard = next;
        next.Begin();
        if (ViewModel is { AreAnimationsEnabled: false })
        {
            next.SkipToFill();
        }
    }

    private void OnCloseStoryboardCompleted(object? sender, object e)
    {
        // The bar may have been reopened while it was sinking.
        if (ViewModel is not { IsOpen: true })
        {
            Visibility = Visibility.Collapsed;
        }
    }

    private void OnFindOpened(object? sender, EventArgs e)
    {
        // Queued after input, so the shortcut's own key is handled and a closing menu has returned focus before the box takes it.
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, FocusFindBox);
    }

    private void FocusFindBox()
    {
        if (ViewModel is not { IsOpen: true })
        {
            return;
        }

        FindBox.Focus(FocusState.Programmatic);
        FindBox.SelectAll();
    }

    private void OnBarPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        bool fromFindBox = ReferenceEquals(e.OriginalSource, FindBox);
        e.Handled = e.Key switch
        {
            VirtualKey.Escape => Close(viewModel),
            VirtualKey.Enter => fromFindBox && Step(viewModel, IsShiftDown()),
            _ => false
        };
    }

    private static bool Close(FindBarViewModel viewModel)
    {
        viewModel.CloseCommand.Execute(null);
        return true;
    }
}
