using System.ComponentModel;
using cScratch.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;

namespace cScratch.Picker;

/// <summary>The open, close and results motion: the pill grows into the search box, the results slide out beneath it and the smoke fades in.</summary>
public sealed partial class PickerView
{
    // Metric keys in ScratchMetrics.xaml that the animations also need.
    private const string ClosedWidthKey = "ScratchPickerClosedWidth";
    private const string OpenWidthKey = "ScratchPickerOpenWidth";

    // Must match the VisualState names in PickerView.xaml.
    private const string NormalStateName = "NormalStatus";
    private const string InfoStateName = "InfoStatus";
    private const string ErrorStateName = "ErrorStatus";
    private const string SuccessStateName = "SuccessStatus";

    private const double HiddenOpacity = 0;
    private const double ShownOpacity = 1;
    private const double RestingOffset = 0;
    private const double NoHeight = 0;

    private readonly Storyboard openStoryboard;
    private readonly Storyboard closeStoryboard;
    private readonly Storyboard messageInStoryboard;
    private readonly Storyboard messageOutStoryboard;
    private Storyboard? activeMessageStoryboard;
    private Storyboard? activeSurfaceStoryboard;
    private Storyboard? activeResultsStoryboard;
    private bool areResultsShown;
    private bool isMessageShown;

    private static double ReadMetric(string key)
    {
        return (double)Application.Current.Resources[key];
    }

    private static string ToStateName(StatusKind kind)
    {
        return kind switch
        {
            StatusKind.Normal => NormalStateName,
            StatusKind.Info => InfoStateName,
            StatusKind.Error => ErrorStateName,
            StatusKind.Success => SuccessStateName,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown status kind.")
        };
    }

    // Cross-fades the prompt and the message inside the pill; only these two inner layers move, so it cannot clash with the open and close animations.
    private Storyboard CreateMessageStoryboard(bool showMessage)
    {
        PickerMotionStep step = showMessage ? PickerMotion.MessageIn : PickerMotion.MessageOut;
        Storyboard storyboard = new();
        PickerMotion.Animate(storyboard, PromptContent, PickerMotion.OpacityProperty, showMessage ? HiddenOpacity : ShownOpacity, step, false);
        PickerMotion.Animate(storyboard, MessageContent, PickerMotion.OpacityProperty, showMessage ? ShownOpacity : HiddenOpacity, step, false);
        return storyboard;
    }

    private void OnStatusPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(StatusBarViewModel.Kind) or nameof(StatusBarViewModel.Text))
        {
            UpdateMessageState();
        }
    }

    private void UpdateMessageState()
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        StatusKind kind = viewModel.Status.Kind;
        bool showMessage = kind != StatusKind.Normal;
        if (showMessage)
        {
            // State names, not the x:Name fields, because those fields can still be null before the states are realized.
            VisualStateManager.GoToState(this, ToStateName(kind), false);
            MessageText.Text = viewModel.Status.Text;
        }

        // The message layer keeps its last text and glyph while it fades out, instead of emptying at once.
        if (showMessage == isMessageShown)
        {
            return;
        }

        isMessageShown = showMessage;
        activeMessageStoryboard?.SkipToFill();
        Storyboard next = showMessage ? messageInStoryboard : messageOutStoryboard;
        activeMessageStoryboard = next;
        Start(next);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(PickerViewModel.IsOpen):
                OnIsOpenChanged();
                break;
            case nameof(PickerViewModel.Results):
                OnResultsChanged();
                break;
            case nameof(PickerViewModel.ListHeight):
                OnListHeightChanged();
                break;
        }
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        SearchSurface.MaxWidth = Math.Max(0, e.NewSize.Width - (2 * PickerMotion.WindowEdgeMargin));
    }

    private void OnResultsHostSizeChanged(object sender, SizeChangedEventArgs e)
    {
        ResultsClip.Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height);
    }

    private void OnIsOpenChanged()
    {
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        if (viewModel.IsOpen)
        {
            PlayOpen();
            ShowOpeningResults();
            return;
        }

        PlayClose();
    }

    // While closed the list keeps its rows so the exit animation has something to show; they are cleared once it ends.
    private void OnResultsChanged()
    {
        if (ViewModel is not { IsOpen: true } viewModel || viewModel.Results.Count == 0)
        {
            return;
        }

        ResultsList.ItemsSource = viewModel.Results;
    }

    private void OnListHeightChanged()
    {
        ApplyListHeight(PickerMotion.ResultsIn);
    }

    // Everything is listed the moment the picker opens, so its rows slide out once the box has started to grow.
    private void ShowOpeningResults()
    {
        OnResultsChanged();
        ApplyListHeight(PickerMotion.ResultsOpenIn);
    }

    private void ApplyListHeight(PickerMotionStep revealStep)
    {
        if (ViewModel is not { IsOpen: true } viewModel)
        {
            return;
        }

        if (viewModel.ListHeight <= NoHeight)
        {
            HideResults();
            return;
        }

        ResultsList.Height = viewModel.ListHeight;
        RevealResults(viewModel.ListHeight, revealStep);
    }

    private Storyboard CreateOpenStoryboard()
    {
        Storyboard storyboard = new();
        PickerMotion.Animate(storyboard, SearchSurface, PickerMotion.WidthProperty, ReadMetric(OpenWidthKey), PickerMotion.GrowIn, true);
        PickerMotion.Animate(storyboard, Overlay, PickerMotion.OpacityProperty, ShownOpacity, PickerMotion.OverlayIn, false);
        PickerMotion.Animate(storyboard, OpenChrome, PickerMotion.OpacityProperty, ShownOpacity, PickerMotion.ChromeIn, false);
        PickerMotion.Animate(storyboard, PillChrome, PickerMotion.OpacityProperty, HiddenOpacity, PickerMotion.ChromeIn, false);
        PickerMotion.Animate(storyboard, PromptLayer, PickerMotion.OpacityProperty, HiddenOpacity, PickerMotion.PromptOut, false);
        PickerMotion.Animate(storyboard, SearchLayer, PickerMotion.OpacityProperty, ShownOpacity, PickerMotion.SearchIn, false);
        return storyboard;
    }

    private Storyboard CreateCloseStoryboard()
    {
        Storyboard storyboard = new();
        PickerMotion.Animate(storyboard, SearchSurface, PickerMotion.WidthProperty, ReadMetric(ClosedWidthKey), PickerMotion.ShrinkOut, true);
        PickerMotion.Animate(storyboard, Overlay, PickerMotion.OpacityProperty, HiddenOpacity, PickerMotion.OverlayOut, false);
        PickerMotion.Animate(storyboard, OpenChrome, PickerMotion.OpacityProperty, HiddenOpacity, PickerMotion.ChromeOut, false);
        PickerMotion.Animate(storyboard, PillChrome, PickerMotion.OpacityProperty, ShownOpacity, PickerMotion.ChromeOut, false);
        PickerMotion.Animate(storyboard, SearchLayer, PickerMotion.OpacityProperty, HiddenOpacity, PickerMotion.SearchOut, false);
        PickerMotion.Animate(storyboard, PromptLayer, PickerMotion.OpacityProperty, ShownOpacity, PickerMotion.PromptIn, false);
        return storyboard;
    }

    private void PlayOpen()
    {
        StartSurface(openStoryboard);
    }

    private void PlayClose()
    {
        StartSurface(closeStoryboard);
        HideResults();
    }

    // Finishing the interrupted animation first keeps its delayed parts from firing after the opposite one has started.
    private void StartSurface(Storyboard next)
    {
        activeSurfaceStoryboard?.SkipToFill();
        activeSurfaceStoryboard = next;
        Start(next);
    }

    private void StartResults(Storyboard next)
    {
        activeResultsStoryboard?.SkipToFill();
        activeResultsStoryboard = next;
        Start(next);
    }

    private void RevealResults(double height, PickerMotionStep step)
    {
        Storyboard storyboard = new();
        if (!areResultsShown)
        {
            areResultsShown = true;
            ResultsHost.Visibility = Visibility.Visible;
            PickerMotion.Animate(storyboard, ResultsList, PickerMotion.OpacityProperty, ShownOpacity, step, false);
            PickerMotion.Animate(storyboard, ResultsTransform, PickerMotion.TranslateYProperty, RestingOffset, step, false);
        }

        PickerMotion.Animate(storyboard, ResultsHost, PickerMotion.HeightProperty, height, step, true);
        StartResults(storyboard);
    }

    private void HideResults()
    {
        if (!areResultsShown)
        {
            return;
        }

        areResultsShown = false;
        Storyboard storyboard = new();
        PickerMotion.Animate(storyboard, ResultsList, PickerMotion.OpacityProperty, HiddenOpacity, PickerMotion.ResultsOut, false);
        PickerMotion.Animate(storyboard, ResultsTransform, PickerMotion.TranslateYProperty, PickerMotion.ResultsSlideOffset, PickerMotion.ResultsOut, false);
        PickerMotion.Animate(storyboard, ResultsHost, PickerMotion.HeightProperty, NoHeight, PickerMotion.ResultsOut, true);
        storyboard.Completed += OnResultsHidden;
        StartResults(storyboard);
    }

    // A reveal that began meanwhile owns the host again, so only a still-hidden list is collapsed and emptied.
    private void OnResultsHidden(object? sender, object e)
    {
        if (areResultsShown)
        {
            return;
        }

        ResultsHost.Visibility = Visibility.Collapsed;
        ResultsList.ItemsSource = null;
    }

    private void Start(Storyboard storyboard)
    {
        storyboard.Begin();
        if (ViewModel is { AreAnimationsEnabled: false })
        {
            storyboard.SkipToFill();
        }
    }
}
