using cScratch.Editor;
using cScratch.Services;
using cScratch.Shell;
using cScratch.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace cScratch;

public sealed partial class MainWindow : Window
{
    private const string AppIconRelativePath = @"Assets\AppIcon.ico";

    private readonly StartupTrace trace;
    private readonly CanvasEditorPresenter editorPresenter;

    public MainWindow(
        MainViewModel viewModel,
        CanvasEditorPresenter presenter,
        ShellAccelerators accelerators,
        IFullWindowPageService fullWindowPages,
        IMotionSettings motionSettings,
        StartupTrace startupTrace)
    {
        trace = startupTrace;
        editorPresenter = presenter;
        trace.Mark("MainWindow ctor: before InitializeComponent");
        ViewModel = viewModel;
        InitializeComponent();
        trace.Mark("MainWindow ctor: after InitializeComponent");

        // A file URI, because ms-appx resolution of loose content files is unreliable in unpackaged apps.
        string iconPath = Path.Combine(AppContext.BaseDirectory, AppIconRelativePath);
        AppWindow.SetIcon(iconPath);
        AppTitleBar.IconSource = new ImageIconSource { ImageSource = new BitmapImage(new Uri(iconPath)) };

        // The TitleBar control computes the drag and passthrough regions for its content itself.
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        trace.Mark("MainWindow ctor: title bar set");

        PageHost.Service = fullWindowPages;
        PageHost.Motion = motionSettings;
        editorPresenter.EditorLoaded += OnEditorLoaded;
        viewModel.AttachEditor(editorPresenter.Attach(EditorSlot));
        trace.Mark("MainWindow ctor: after AttachEditor");
        ShellToolMenu.Populate(ToolsMenu, viewModel.ToolEntries);
        accelerators.Attach(RootGrid, viewModel);
        trace.Mark("MainWindow ctor: after accelerators");
        Activated += OnFirstActivated;
        CompositionTarget.Rendering += OnFirstRendering;
        trace.Mark("MainWindow ctor: end");
    }

    public MainViewModel ViewModel { get; }

    // x:Bind invokes page functions through the instance, so this cannot be static.
    private Visibility ToPickerVisibility(bool isFullWindowPageOpen)
    {
        return isFullWindowPageOpen ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnTitleBarSizeChanged(object sender, SizeChangedEventArgs e)
    {
        CommandPicker.TitleBarHeight = e.NewSize.Height;
    }

    private void OnEditorLoaded(object? sender, EventArgs e)
    {
        editorPresenter.EditorLoaded -= OnEditorLoaded;
        trace.Mark("Editor loaded");
    }

    private void OnFirstRendering(object? sender, object e)
    {
        CompositionTarget.Rendering -= OnFirstRendering;
        trace.Mark("First frame rendered");
    }

    private void OnFirstActivated(object sender, WindowActivatedEventArgs args)
    {
        trace.Mark($"Window activated: {args.WindowActivationState}");

        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            return;
        }

        // Only the launch needs this; later activations keep whatever had focus.
        Activated -= OnFirstActivated;
        ViewModel.FocusEditorAfterLaunch();
    }
}
