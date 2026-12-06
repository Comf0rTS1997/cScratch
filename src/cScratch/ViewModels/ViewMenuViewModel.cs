using cScratch.Core.Editing;
using cScratch.Core.Settings;
using cScratch.Editor;
using cScratch.Services;
using cScratch.Workbench;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.ViewModels;

/// <summary>The View menu: zoom, line numbers, whitespace marks, the editor font, the tab layout and the workbench panel.</summary>
public sealed partial class ViewMenuViewModel : ObservableObject
{
    private const int ZoomInSteps = 1;
    private const int ZoomOutSteps = -1;

    private readonly IEditorHost editorHost;
    private readonly IAppSettingsStore settingsStore;
    private readonly IWorkbenchService workbench;
    private readonly ShellAvailability availability;
    private readonly StatusBarViewModel status;

    public ViewMenuViewModel(
        IEditorHost editorHost,
        IAppSettingsStore settingsStore,
        IWorkbenchService workbench,
        ShellAvailability availability,
        StatusBarViewModel status)
    {
        this.editorHost = editorHost;
        this.settingsStore = settingsStore;
        this.workbench = workbench;
        this.availability = availability;
        this.status = status;
        AppSettings stored = settingsStore.Load();
        ShowLineNumbers = stored.ShowLineNumbers;
        WordWrap = stored.WordWrap;
        ShowInvisibles = stored.ShowInvisibles;
        EditorFont = AppEditorFont.Create(stored.EditorFontFamily, stored.EditorFontSize);
        TabLayout = AppTabLayout.Create(stored.TabWidth, stored.AlignTabsToTabStops);
        IsWorkbenchOpen = workbench.IsOpen;
        settingsStore.Saved += OnSettingsSaved;
        workbench.StateChanged += OnWorkbenchStateChanged;
        availability.Changed += OnAvailabilityChanged;
    }

    /// <summary>The workbench the side panel in the main window shows.</summary>
    public IWorkbenchService Workbench => workbench;

    /// <summary>Two-way from the menu toggle; a change from the menu is saved, one from the settings store is not saved again.</summary>
    [ObservableProperty]
    public partial bool ShowLineNumbers { get; set; }

    /// <summary>Two-way from the menu toggle, saved like the line numbers setting; the editor applies it through the window binding.</summary>
    [ObservableProperty]
    public partial bool WordWrap { get; set; }

    /// <summary>Two-way from the menu toggle, saved like the line numbers setting; the editor draws the marks through the window binding.</summary>
    [ObservableProperty]
    public partial bool ShowInvisibles { get; set; }

    /// <summary>The font the settings page chose, which the editor applies through the window binding.</summary>
    [ObservableProperty]
    public partial AppEditorFont EditorFont { get; private set; }

    /// <summary>The tab width and tab stop alignment the settings page chose, which the editor applies through the window binding.</summary>
    [ObservableProperty]
    public partial AppTabLayout TabLayout { get; private set; }

    [ObservableProperty]
    public partial bool IsWorkbenchOpen { get; private set; }

    partial void OnWordWrapChanged(bool value)
    {
        if (settingsStore.Load().WordWrap == value)
        {
            return;
        }

        status.RunAndReport(() => settingsStore.Save(settingsStore.Load() with { WordWrap = value }));
    }

    partial void OnShowLineNumbersChanged(bool value)
    {
        if (settingsStore.Load().ShowLineNumbers == value)
        {
            return;
        }

        status.RunAndReport(() => settingsStore.Save(settingsStore.Load() with { ShowLineNumbers = value }));
    }

    partial void OnShowInvisiblesChanged(bool value)
    {
        if (settingsStore.Load().ShowInvisibles == value)
        {
            return;
        }

        status.RunAndReport(() => settingsStore.Save(settingsStore.Load() with { ShowInvisibles = value }));
    }

    private bool CanUseEditor()
    {
        return availability.CanUseEditor;
    }

    [RelayCommand(CanExecute = nameof(CanUseEditor))]
    private void ZoomIn()
    {
        status.RunAndReport(() => ChangeZoom(ZoomInSteps));
    }

    [RelayCommand(CanExecute = nameof(CanUseEditor))]
    private void ZoomOut()
    {
        status.RunAndReport(() => ChangeZoom(ZoomOutSteps));
    }

    [RelayCommand(CanExecute = nameof(CanUseEditor))]
    private void ResetZoom()
    {
        status.RunAndReport(() => editorHost.Surface.ZoomFactor = EditZoom.Default);
    }

    [RelayCommand]
    private void ToggleWorkbench()
    {
        workbench.Toggle();

        // The toggle button flips itself on click, so the state is pushed again even when nothing opened.
        IsWorkbenchOpen = workbench.IsOpen;
        OnPropertyChanged(nameof(IsWorkbenchOpen));
    }

    private void ChangeZoom(int steps)
    {
        IScratchEditorSurface editor = editorHost.Surface;
        editor.ZoomFactor = EditZoom.StepBy(editor.ZoomFactor, steps);
    }

    private void OnSettingsSaved(object? sender, AppSettings settings)
    {
        ShowLineNumbers = settings.ShowLineNumbers;
        WordWrap = settings.WordWrap;
        ShowInvisibles = settings.ShowInvisibles;
        EditorFont = AppEditorFont.Create(settings.EditorFontFamily, settings.EditorFontSize);
        TabLayout = AppTabLayout.Create(settings.TabWidth, settings.AlignTabsToTabStops);
    }

    private void OnWorkbenchStateChanged(object? sender, EventArgs e)
    {
        IsWorkbenchOpen = workbench.IsOpen;
    }

    private void OnAvailabilityChanged(object? sender, EventArgs e)
    {
        ZoomInCommand.NotifyCanExecuteChanged();
        ZoomOutCommand.NotifyCanExecuteChanged();
        ResetZoomCommand.NotifyCanExecuteChanged();
    }
}
