using cScratch.Services;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;

namespace cScratch.Shell;

/// <summary>Covers the toolbar and the editor with the current full-window page: a back button and title above the scrolling page.</summary>
public sealed partial class FullWindowPageHost : UserControl
{
    public static readonly DependencyProperty ServiceProperty = DependencyProperty.Register(
        nameof(Service),
        typeof(IFullWindowPageService),
        typeof(FullWindowPageHost),
        new PropertyMetadata(null, OnServiceChanged));

    public static readonly DependencyProperty MotionProperty = DependencyProperty.Register(
        nameof(Motion),
        typeof(IMotionSettings),
        typeof(FullWindowPageHost),
        new PropertyMetadata(null));

    private const string OpenStoryboardKey = "OpenStoryboard";
    private const string CloseStoryboardKey = "CloseStoryboard";

    private readonly Storyboard openStoryboard;
    private readonly Storyboard closeStoryboard;
    private IFullWindowPage? shownPage;

    public FullWindowPageHost()
    {
        CloseCommand = new RelayCommand(Close);
        InitializeComponent();
        openStoryboard = (Storyboard)Resources[OpenStoryboardKey];
        closeStoryboard = (Storyboard)Resources[CloseStoryboardKey];
        closeStoryboard.Completed += OnCloseStoryboardCompleted;
    }

    public IFullWindowPageService? Service
    {
        get => (IFullWindowPageService?)GetValue(ServiceProperty);
        set => SetValue(ServiceProperty, value);
    }

    /// <summary>Tells whether the user allows animations; without it the page just appears and disappears.</summary>
    public IMotionSettings? Motion
    {
        get => (IMotionSettings?)GetValue(MotionProperty);
        set => SetValue(MotionProperty, value);
    }

    public IRelayCommand CloseCommand { get; }

    private bool AreAnimationsEnabled => Motion?.AreAnimationsEnabled ?? false;

    private static void OnServiceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        FullWindowPageHost host = (FullWindowPageHost)sender;
        if (args.OldValue is IFullWindowPageService oldService)
        {
            oldService.StateChanged -= host.OnStateChanged;
        }

        if (args.NewValue is IFullWindowPageService newService)
        {
            newService.StateChanged += host.OnStateChanged;
        }

        host.ApplyState(false);
    }

    private void Close()
    {
        Service?.Close();
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        ApplyState(true);
    }

    private void OnCloseAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        Close();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        // The mouse's back button leaves the page, as it does in a browser or Notepad.
        if (!e.GetCurrentPoint(this).Properties.IsXButton1Pressed)
        {
            return;
        }

        e.Handled = true;
        Close();
    }

    private void ApplyState(bool animate)
    {
        if (Service is { IsOpen: true, CurrentPage: { } page })
        {
            Open(page, animate);
            return;
        }

        Hide(animate);
    }

    private void Open(IFullWindowPage page, bool animate)
    {
        bool wasVisible = Visibility == Visibility.Visible;
        closeStoryboard.Stop();
        if (!ReferenceEquals(page, shownPage))
        {
            shownPage = page;
            PageHost.Content = page.View;
            PageTitle.Text = page.Title;
            PageScroller.ChangeView(null, 0, null, true);
        }

        Visibility = Visibility.Visible;
        if (animate && !wasVisible && AreAnimationsEnabled)
        {
            openStoryboard.Begin();
        }

        // Queued so the page has been laid out, and the menu or picker that opened it has given focus back.
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, FocusPage);
    }

    private void Hide(bool animate)
    {
        if (Visibility == Visibility.Collapsed)
        {
            return;
        }

        openStoryboard.Stop();
        if (animate && AreAnimationsEnabled)
        {
            closeStoryboard.Begin();
            return;
        }

        Collapse();
    }

    private void OnCloseStoryboardCompleted(object? sender, object e)
    {
        // The page may have been reopened while it was sliding out.
        if (Service is not { IsOpen: true })
        {
            Collapse();
        }
    }

    private void Collapse()
    {
        closeStoryboard.Stop();
        Visibility = Visibility.Collapsed;
        PageHost.Content = null;
        shownPage = null;
    }

    private void FocusPage()
    {
        if (shownPage is null || Visibility != Visibility.Visible || IsFocusInsideHost())
        {
            return;
        }

        // Without a focused control inside, Escape would never reach the page.
        UIElement target = FocusManager.FindFirstFocusableElement(shownPage.View) as UIElement ?? BackButton;
        target.Focus(FocusState.Programmatic);
    }

    private bool IsFocusInsideHost()
    {
        DependencyObject? node = XamlRoot is null ? null : FocusManager.GetFocusedElement(XamlRoot) as DependencyObject;
        while (node is not null)
        {
            if (ReferenceEquals(node, this))
            {
                return true;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return false;
    }
}
