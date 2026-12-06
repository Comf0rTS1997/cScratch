using cScratch.Core.Scripting;
using cScratch.Editor;
using cScratch.Find;
using cScratch.Services;
using cScratch.Settings;
using cScratch.Shell;
using cScratch.Tools;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.ViewModels;

/// <summary>Commands behind the menus and shortcuts.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private const string EditorFailureSource = "Editor";

    private readonly IScriptManager scriptManager;
    private readonly IScriptRunner scriptRunner;
    private readonly IEditorHost editorHost;
    private readonly IUiDispatcher uiDispatcher;
    private readonly ISystemBeep systemBeep;
    private readonly ISettingsDialogService settingsDialog;
    private readonly IAppLifetime appLifetime;
    private readonly IScriptsFolderLauncher scriptsFolderLauncher;
    private readonly IToolRunner toolRunner;
    private readonly IAboutService aboutService;
    private readonly IFullWindowPageService fullWindowPages;
    private readonly ShellAvailability availability;

    public MainViewModel(
        IScriptManager scriptManager,
        IScriptRunner scriptRunner,
        IEditorHost editorHost,
        PickerViewModel picker,
        StatusBarViewModel status,
        IFullWindowPageService fullWindowPages,
        EditMenuViewModel edit,
        FindBarViewModel find,
        ViewMenuViewModel view,
        ToolCatalog toolCatalog,
        IUiDispatcher uiDispatcher,
        ISystemBeep systemBeep,
        ISettingsDialogService settingsDialog,
        IAppLifetime appLifetime,
        IScriptsFolderLauncher scriptsFolderLauncher,
        IToolRunner toolRunner,
        IAboutService aboutService,
        ShellAvailability availability)
    {
        this.scriptManager = scriptManager;
        this.scriptRunner = scriptRunner;
        this.editorHost = editorHost;
        this.uiDispatcher = uiDispatcher;
        this.systemBeep = systemBeep;
        this.settingsDialog = settingsDialog;
        this.appLifetime = appLifetime;
        this.scriptsFolderLauncher = scriptsFolderLauncher;
        this.toolRunner = toolRunner;
        this.aboutService = aboutService;
        this.fullWindowPages = fullWindowPages;
        this.availability = availability;
        Picker = picker;
        Status = status;
        Edit = edit;
        Find = find;
        View = view;
        ToolEntries = [.. toolCatalog.Tools.Select(CreateToolEntry)];
        Picker.Closed += OnPickerClosed;
        Find.Closed += OnFindClosed;
        availability.Changed += OnAvailabilityChanged;
        fullWindowPages.StateChanged += OnFullWindowPagesChanged;
    }

    public PickerViewModel Picker { get; }

    public StatusBarViewModel Status { get; }

    public EditMenuViewModel Edit { get; }

    public FindBarViewModel Find { get; }

    public ViewMenuViewModel View { get; }

    /// <summary>True while a full-window page covers the toolbar and the editor, which hides the command pill.</summary>
    [ObservableProperty]
    public partial bool IsFullWindowPageOpen { get; private set; }

    /// <summary>The Tools menu items, one per catalog tool.</summary>
    public IReadOnlyList<ToolMenuEntry> ToolEntries { get; }

    public void AttachEditor(IScratchEditorSurface editorSurface)
    {
        ArgumentNullException.ThrowIfNull(editorSurface);
        editorHost.Attach(editorSurface);
        editorSurface.OperationFailed += OnEditorOperationFailed;
        editorSurface.CompareRequested += OnEditorCompareRequested;
        Edit.Attach(editorSurface);
    }

    public Task InitializeAsync()
    {
        Status.ShowNormal();
        return Status.RunAndReportAsync(LoadScriptsAsync);
    }

    /// <summary>Puts the caret in the editor once the window is up, after the framework has placed its own initial focus.</summary>
    public void FocusEditorAfterLaunch()
    {
        PostFocusEditor();
    }

    private Task LoadScriptsAsync()
    {
        scriptManager.MessagePosted += OnMessagePosted;
        return scriptManager.LoadAsync();
    }

    private bool CanUseShell()
    {
        return availability.CanUseShell;
    }

    private bool CanUseEditor()
    {
        return availability.CanUseEditor;
    }

    private bool CanStartRun()
    {
        return availability.CanStartRun;
    }

    [RelayCommand(CanExecute = nameof(CanStartRun))]
    private void OpenPicker()
    {
        if (!CanStartRun())
        {
            return;
        }

        Picker.Open();
    }

    [RelayCommand(CanExecute = nameof(CanStartRun))]
    private Task ReExecuteLastScriptAsync()
    {
        if (!CanStartRun())
        {
            return Task.CompletedTask;
        }

        return RunAfterPickerAsync(() => Status.RunAndReportAsync(RunLastScriptAsync));
    }

    [RelayCommand(CanExecute = nameof(CanUseShell))]
    private Task ReloadScriptsAsync()
    {
        if (!CanUseShell())
        {
            return Task.CompletedTask;
        }

        return RunAfterPickerAsync(() => Status.RunAndReportAsync(scriptManager.ReloadAsync));
    }

    [RelayCommand(CanExecute = nameof(CanStartRun))]
    private Task ClearAsync()
    {
        return RunAfterPickerAsync(ClearEditor);
    }

    [RelayCommand(CanExecute = nameof(CanUseShell))]
    private Task OpenSettingsAsync()
    {
        if (!CanUseShell())
        {
            return Task.CompletedTask;
        }

        return RunAfterPickerAsync(() => Status.RunAndReportAsync(settingsDialog.ShowAsync));
    }

    [RelayCommand]
    private void Exit()
    {
        appLifetime.Exit();
    }

    [RelayCommand]
    private Task OpenScriptsFolderAsync()
    {
        return Status.RunAndReportAsync(scriptsFolderLauncher.OpenAsync);
    }

    [RelayCommand(CanExecute = nameof(CanUseEditor))]
    private Task OpenFindAsync()
    {
        if (!CanUseEditor())
        {
            return Task.CompletedTask;
        }

        return RunAfterPickerAsync(ShowFind);
    }

    [RelayCommand(CanExecute = nameof(CanUseShell))]
    private Task OpenAboutAsync()
    {
        if (!CanUseShell())
        {
            return Task.CompletedTask;
        }

        return RunAfterPickerAsync(ShowAbout);
    }

    /// <summary>A command pressed over the picker closes it and runs once the editor has its focus back.</summary>
    private Task RunAfterPickerAsync(Func<Task> run)
    {
        if (!Picker.IsOpen)
        {
            return run();
        }

        Picker.CloseCommand.Execute(null);

        // Every run passed here reports its own failures, so the task never faults and needs no observer.
        _ = uiDispatcher.TryPostAfterInput(() => _ = run());
        return Task.CompletedTask;
    }

    private Task ClearEditor()
    {
        if (CanStartRun())
        {
            Status.RunAndReport(() => editorHost.Surface.ReplaceAll(string.Empty));
        }

        return Task.CompletedTask;
    }

    private Task ShowFind()
    {
        Status.RunAndReport(Find.Open);
        return Task.CompletedTask;
    }

    private Task ShowAbout()
    {
        Status.RunAndReport(aboutService.Show);
        return Task.CompletedTask;
    }

    private async Task RunLastScriptAsync()
    {
        Script? lastScript = scriptManager.LastScript;
        if (lastScript is null)
        {
            systemBeep.Beep();
            return;
        }

        Status.ShowNormal();
        await scriptRunner.RunAsync(lastScript);
    }

    private void PostFocusEditor()
    {
        // A false result only means the app is shutting down, so there is no editor left to focus.
        _ = uiDispatcher.TryPostAfterInput(() => Status.RunAndReport(() => editorHost.Surface.FocusEditor()));
    }

    private void OnPickerClosed(object? sender, EventArgs e)
    {
        // Focusing later keeps the key that closed the picker, such as Enter, from also typing into the editor.
        PostFocusEditor();
    }

    private void OnFindClosed(object? sender, EventArgs e)
    {
        // Focusing later keeps the key that closed the bar, such as Escape, from also reaching the editor.
        PostFocusEditor();
    }

    private void OnFullWindowPagesChanged(object? sender, EventArgs e)
    {
        bool wasOpen = IsFullWindowPageOpen;
        IsFullWindowPageOpen = fullWindowPages.IsOpen;
        if (wasOpen && !IsFullWindowPageOpen)
        {
            PostFocusEditor();
        }
    }

    private void OnAvailabilityChanged(object? sender, EventArgs e)
    {
        OpenPickerCommand.NotifyCanExecuteChanged();
        ReExecuteLastScriptCommand.NotifyCanExecuteChanged();
        ReloadScriptsCommand.NotifyCanExecuteChanged();
        ClearCommand.NotifyCanExecuteChanged();
        OpenSettingsCommand.NotifyCanExecuteChanged();
        OpenAboutCommand.NotifyCanExecuteChanged();
        OpenFindCommand.NotifyCanExecuteChanged();
        NotifyToolCommands();
    }

    // The editor's own gesture for comparing selections runs the same command as the menu and the shortcut.
    private void OnEditorCompareRequested(object? sender, EventArgs e)
    {
        ToolMenuEntry? compare = ToolEntries.FirstOrDefault(entry => entry.Kind == ToolKind.CompareSelections);
        if (compare is null || !compare.Command.CanExecute(null))
        {
            return;
        }

        Status.RunAndReport(() => compare.Command.Execute(null));
    }

    private void OnEditorOperationFailed(object? sender, Exception exception)
    {
        Status.ShowFailure(EditorFailureSource, exception);
    }

    private void OnMessagePosted(object? sender, ScriptMessage message)
    {
        // A false result only means the app is shutting down, so there is no status bar left to show it.
        _ = uiDispatcher.TryPost(() => Status.Enqueue(message));
    }
}
