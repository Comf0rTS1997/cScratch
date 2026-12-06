using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace cScratch.Workbench;

/// <summary>The right-hand side panel: header with a collapse button, a scrollable page area and a grip that resizes it.</summary>
public sealed partial class WorkbenchHost : UserControl
{
    public static readonly DependencyProperty ServiceProperty = DependencyProperty.Register(
        nameof(Service),
        typeof(IWorkbenchService),
        typeof(WorkbenchHost),
        new PropertyMetadata(null, OnServiceChanged));

    private const string OpenStoryboardKey = "OpenStoryboard";
    private const string CloseStoryboardKey = "CloseStoryboard";

    // The system setting that switches off non-essential motion.
    private readonly UISettings uiSettings = new();
    private readonly Storyboard openStoryboard;
    private readonly Storyboard closeStoryboard;
    private IWorkbenchPage? shownPage;
    private XamlRoot? watchedRoot;
    private double dragStartWidth;

    public WorkbenchHost()
    {
        HomeCommand = new RelayCommand(GoHome);
        InitializeComponent();
        openStoryboard = (Storyboard)Resources[OpenStoryboardKey];
        closeStoryboard = (Storyboard)Resources[CloseStoryboardKey];
        closeStoryboard.Completed += OnCloseStoryboardCompleted;
        Grip.DragStarted += OnGripDragStarted;
        Grip.DragDelta += OnGripDragDelta;
        Grip.DragCompleted += OnGripDragCompleted;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public IWorkbenchService? Service
    {
        get => (IWorkbenchService?)GetValue(ServiceProperty);
        set => SetValue(ServiceProperty, value);
    }

    public IRelayCommand HomeCommand { get; }

    private bool IsWorkbenchOpen => Service is { IsOpen: true, CurrentPage: not null };

    // The home page is where back leads, so it has nowhere further to go.
    private bool CanGoHome => shownPage is not null and not WorkbenchHomePage;

    private static void OnServiceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        WorkbenchHost host = (WorkbenchHost)sender;
        if (args.OldValue is IWorkbenchService oldService)
        {
            oldService.StateChanged -= host.OnStateChanged;
            oldService.FocusRequested -= host.OnFocusRequested;
        }

        if (args.NewValue is IWorkbenchService newService)
        {
            newService.StateChanged += host.OnStateChanged;
            newService.FocusRequested += host.OnFocusRequested;
        }

        host.ApplyState(false);
    }

    private void GoHome()
    {
        Service?.ShowHome();
    }

    private void OnHomeAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        // Alt+Left elsewhere, such as in the editor, is not ours to take.
        if (!CanGoHome || !IsFocusInside())
        {
            return;
        }

        args.Handled = true;
        GoHome();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        // The mouse's back button leaves the page, as it does in a browser or Notepad.
        if (!CanGoHome || !e.GetCurrentPoint(this).Properties.IsXButton1Pressed)
        {
            return;
        }

        e.Handled = true;
        GoHome();
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        ApplyState(true);
    }

    private void OnFocusRequested(object? sender, EventArgs e)
    {
        // Queued so the page has been laid out, and the picker or menu that started the tool has given focus back.
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, FocusPage);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        WatchWindowSize();
        ApplyWidth();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (watchedRoot is not null)
        {
            watchedRoot.Changed -= OnXamlRootChanged;
            watchedRoot = null;
        }
    }

    private void WatchWindowSize()
    {
        if (XamlRoot is not { } root || ReferenceEquals(root, watchedRoot))
        {
            return;
        }

        if (watchedRoot is not null)
        {
            watchedRoot.Changed -= OnXamlRootChanged;
        }

        root.Changed += OnXamlRootChanged;
        watchedRoot = root;
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        // A smaller window shrinks the panel without forgetting the width the user chose.
        ApplyWidth();
    }

    private void OnGripDragStarted(object? sender, EventArgs e)
    {
        dragStartWidth = ActualWidth;
    }

    private void OnGripDragDelta(object? sender, double delta)
    {
        // The panel sits on the right, so dragging left makes it wider.
        Width = WorkbenchLayout.Clamp(dragStartWidth - delta, WindowWidth());
    }

    private void OnGripDragCompleted(object? sender, EventArgs e)
    {
        Service?.CommitWidth(Width);
    }

    private double WindowWidth()
    {
        return XamlRoot?.Size.Width ?? double.PositiveInfinity;
    }

    private void ApplyWidth()
    {
        if (Service is { } service)
        {
            Width = WorkbenchLayout.Clamp(service.Width, WindowWidth());
        }
    }

    private void ApplyState(bool animate)
    {
        UpdatePage(Service?.CurrentPage);
        if (IsWorkbenchOpen)
        {
            Open(animate);
            return;
        }

        Hide(animate);
    }

    private void UpdatePage(IWorkbenchPage? page)
    {
        if (ReferenceEquals(page, shownPage))
        {
            return;
        }

        if (shownPage is not null)
        {
            shownPage.HeaderChanged -= OnPageHeaderChanged;
        }

        shownPage = page;
        PageHost.Content = page?.View;
        PageScroller.ChangeView(null, 0, null, true);
        if (page is not null)
        {
            page.HeaderChanged += OnPageHeaderChanged;
        }

        UpdateHeader();
    }

    private void OnPageHeaderChanged(object? sender, EventArgs e)
    {
        UpdateHeader();
    }

    private void UpdateHeader()
    {
        PageTitle.Text = shownPage?.Title ?? string.Empty;
        PageIcon.Glyph = shownPage?.Glyph ?? string.Empty;
        BackButton.Visibility = CanGoHome ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Open(bool animate)
    {
        bool wasVisible = Visibility == Visibility.Visible;
        closeStoryboard.Stop();
        WatchWindowSize();
        ApplyWidth();
        Visibility = Visibility.Visible;
        if (animate && !wasVisible && uiSettings.AnimationsEnabled)
        {
            openStoryboard.Begin();
        }
    }

    private void Hide(bool animate)
    {
        if (Visibility == Visibility.Collapsed)
        {
            return;
        }

        // A hidden panel must not keep keyboard focus, or typing would go nowhere.
        if (IsFocusInside())
        {
            Service?.ReturnFocusToEditor();
        }

        openStoryboard.Stop();
        if (animate && uiSettings.AnimationsEnabled)
        {
            closeStoryboard.Begin();
            return;
        }

        Collapse();
    }

    private bool IsFocusInside()
    {
        if (XamlRoot is null || FocusManager.GetFocusedElement(XamlRoot) is not DependencyObject focused)
        {
            return false;
        }

        for (DependencyObject? current = focused; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, this))
            {
                return true;
            }
        }

        return false;
    }

    private void OnCloseStoryboardCompleted(object? sender, object e)
    {
        // The panel may have been reopened while it was sliding out.
        if (!IsWorkbenchOpen)
        {
            Collapse();
        }
    }

    private void Collapse()
    {
        closeStoryboard.Stop();
        Visibility = Visibility.Collapsed;
    }

    private void FocusPage()
    {
        if (shownPage?.View is not { } view || !IsWorkbenchOpen)
        {
            return;
        }

        if (FocusManager.FindFirstFocusableElement(view) is UIElement target)
        {
            target.Focus(FocusState.Programmatic);
        }
    }
}
