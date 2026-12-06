using cScratch.Core.Scripting;
using cScratch.Core.Settings;
using cScratch.Services;
using cScratch.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Settings;

/// <summary>State and commands of the settings page: theme, window layout, picker shortcut, scripts folder, font, tabs, line numbers and privacy.</summary>
public sealed partial class SettingsPageViewModel : ObservableObject
{
    private const string NoFolderText = "Nothing selected";
    private const string RecordingPrompt = "Press the new shortcut…";
    private const string DeleteLogsPrompt = "Removes the log files saved on this computer.";
    private const string LogsDeletedMessage = "Saved logs deleted.";

    private static readonly string[] fontFamilySuggestions = [AppEditorFont.DefaultFamily, "Cascadia Code", "Consolas", "Courier New", "Lucida Console"];

    private readonly IAppSettingsStore settingsStore;
    private readonly IThemeService themeService;
    private readonly IFolderPicker folderPicker;
    private readonly IScriptManager scriptManager;
    private readonly IScriptsFolderLauncher scriptsFolderLauncher;
    private readonly IAppLog appLog;
    private readonly IAboutService aboutService;
    private readonly StatusBarViewModel status;
    private bool isLoading;

    public SettingsPageViewModel(
        IAppSettingsStore settingsStore,
        IThemeService themeService,
        IFolderPicker folderPicker,
        IScriptManager scriptManager,
        IScriptsFolderLauncher scriptsFolderLauncher,
        IAppLog appLog,
        IAboutService aboutService,
        StatusBarViewModel status)
    {
        this.settingsStore = settingsStore;
        this.themeService = themeService;
        this.folderPicker = folderPicker;
        this.scriptManager = scriptManager;
        this.scriptsFolderLauncher = scriptsFolderLauncher;
        this.appLog = appLog;
        this.aboutService = aboutService;
        this.status = status;
        ColorSchemeOptions =
        [
            new SettingsThemeOption(AppColorScheme.System, "System"),
            new SettingsThemeOption(AppColorScheme.Light, "Light"),
            new SettingsThemeOption(AppColorScheme.Dark, "Dark")
        ];
        ShortcutText = AppKeyChord.DefaultPicker.ToDisplayString();
        ShortcutProblem = string.Empty;
        DeleteLogsDescription = DeleteLogsPrompt;
        EditorFontFamily = AppEditorFont.DefaultFamily;
        SetTabWidthWithoutSaving(AppTabLayout.DefaultWidth);
    }

    public IReadOnlyList<SettingsThemeOption> ColorSchemeOptions { get; }

    /// <summary>Monospaced fonts that come with Windows; the box also accepts any other name.</summary>
    public IReadOnlyList<string> FontFamilyOptions => fontFamilySuggestions;

    public double MinFontSize => AppEditorFont.MinSize;

    public double MaxFontSize => AppEditorFont.MaxSize;

    public double MinTabWidth => AppTabLayout.MinWidth;

    public double MaxTabWidth => AppTabLayout.MaxWidth;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedColorSchemeLabel))]
    public partial int SelectedColorSchemeIndex { get; set; }

    [ObservableProperty]
    public partial bool ShowLineNumbers { get; set; }

    [ObservableProperty]
    public partial bool RememberWindowLayout { get; set; }

    /// <summary>The chosen family name, which is always usable because the store and SetEditorFontFamily normalize it.</summary>
    [ObservableProperty]
    public partial string EditorFontFamily { get; private set; }

    /// <summary>Two-way from the number box, which may hand over NaN when it is emptied; the change handler corrects it.</summary>
    [ObservableProperty]
    public partial double EditorFontSize { get; set; }

    /// <summary>Two-way from the number box, which may hand over NaN or a fraction; the change handler corrects it.</summary>
    [ObservableProperty]
    public partial double TabWidth { get; set; }

    [ObservableProperty]
    public partial bool AlignTabsToTabStops { get; set; }

    [ObservableProperty]
    public partial bool SaveDiagnosticLogs { get; set; }

    /// <summary>What the delete card says: what the button does, then a confirmation once it has done it.</summary>
    [ObservableProperty]
    public partial string DeleteLogsDescription { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScriptsFolderText))]
    [NotifyCanExecuteChangedFor(nameof(ClearScriptsFolderCommand))]
    public partial string? ScriptsFolder { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShortcutBoxText))]
    public partial string ShortcutText { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShortcutBoxText))]
    public partial bool IsRecordingShortcut { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasShortcutProblem))]
    public partial string ShortcutProblem { get; private set; }

    public string SelectedColorSchemeLabel => SelectedColorSchemeIndex >= 0 && SelectedColorSchemeIndex < ColorSchemeOptions.Count
        ? ColorSchemeOptions[SelectedColorSchemeIndex].Label
        : string.Empty;

    public string ScriptsFolderText => ScriptsFolder ?? NoFolderText;

    public string ShortcutBoxText => IsRecordingShortcut ? RecordingPrompt : ShortcutText;

    public bool HasShortcutProblem => ShortcutProblem.Length > 0;

    /// <summary>Refreshes the view model from the stored settings before the page opens.</summary>
    public void Load()
    {
        isLoading = true;
        try
        {
            AppSettings settings = settingsStore.Load();
            ScriptsFolder = settings.UserScriptsFolder;
            SelectedColorSchemeIndex = IndexOf(settings.ColorScheme);
            ShowLineNumbers = settings.ShowLineNumbers;
            EditorFontFamily = settings.EditorFontFamily;
            EditorFontSize = settings.EditorFontSize;
            TabWidth = settings.TabWidth;
            AlignTabsToTabStops = settings.AlignTabsToTabStops;
            RememberWindowLayout = settings.RememberWindowLayout;
            SaveDiagnosticLogs = settings.SaveDiagnosticLogs;
            DeleteLogsDescription = DeleteLogsPrompt;
            ShortcutText = settings.PickerShortcut.ToDisplayString();
        }
        finally
        {
            isLoading = false;
        }
    }

    public void BeginShortcutRecording()
    {
        ShortcutProblem = string.Empty;
        IsRecordingShortcut = true;
    }

    public void EndShortcutRecording()
    {
        IsRecordingShortcut = false;
    }

    public void ReportShortcutProblem(string problem)
    {
        ArgumentNullException.ThrowIfNull(problem);
        ShortcutProblem = problem;
    }

    /// <summary>Takes a font name from the box; a blank or unusable name means the default, and the box is refreshed to show what was kept.</summary>
    public void SetEditorFontFamily(string? text)
    {
        if (isLoading)
        {
            return;
        }

        string family = AppEditorFont.NormalizeFamily(text);
        if (string.Equals(family, EditorFontFamily, StringComparison.Ordinal))
        {
            // The same family can still be shown differently in the box, such as blank or with spaces around it.
            if (!string.Equals(text, family, StringComparison.Ordinal))
            {
                OnPropertyChanged(nameof(EditorFontFamily));
            }

            return;
        }

        EditorFontFamily = family;
        SaveEditorFont(family, EditorFontSize);
    }

    /// <summary>Saves the combination as the picker shortcut and stops recording; returns false and shows the reason when it is not allowed.</summary>
    public bool TryRecordShortcut(AppKeyChord chord)
    {
        ArgumentNullException.ThrowIfNull(chord);
        string? problem = SettingsShortcutValidator.Validate(chord);
        if (problem is not null)
        {
            ReportShortcutProblem(problem);
            return false;
        }

        bool saved = false;
        status.RunAndReport(() =>
        {
            settingsStore.Save(settingsStore.Load() with { PickerShortcut = chord });
            saved = true;
        });
        if (!saved)
        {
            return false;
        }

        ShortcutText = chord.ToDisplayString();
        ShortcutProblem = string.Empty;
        IsRecordingShortcut = false;
        return true;
    }

    partial void OnSelectedColorSchemeIndexChanged(int value)
    {
        if (isLoading)
        {
            return;
        }

        status.RunAndReport(() => ApplyColorScheme(value));
    }

    partial void OnShowLineNumbersChanged(bool value)
    {
        if (isLoading)
        {
            return;
        }

        status.RunAndReport(() => settingsStore.Save(settingsStore.Load() with { ShowLineNumbers = value }));
    }

    partial void OnEditorFontSizeChanged(double value)
    {
        if (isLoading)
        {
            return;
        }

        double size = AppEditorFont.ClampSize(value);
        if (size != value)
        {
            // Setting the corrected value runs this handler again, which then saves it.
            EditorFontSize = size;
            return;
        }

        SaveEditorFont(EditorFontFamily, size);
    }

    partial void OnTabWidthChanged(double value)
    {
        if (isLoading)
        {
            return;
        }

        int width = AppTabLayout.ClampWidth(value);
        if (width != value)
        {
            // Setting the corrected value runs this handler again, which then saves it.
            TabWidth = width;
            return;
        }

        status.RunAndReport(() => settingsStore.Save(settingsStore.Load() with { TabWidth = width }));
    }

    partial void OnAlignTabsToTabStopsChanged(bool value)
    {
        if (isLoading)
        {
            return;
        }

        status.RunAndReport(() => settingsStore.Save(settingsStore.Load() with { AlignTabsToTabStops = value }));
    }

    partial void OnRememberWindowLayoutChanged(bool value)
    {
        if (isLoading)
        {
            return;
        }

        status.RunAndReport(() => settingsStore.Save(settingsStore.Load() with { RememberWindowLayout = value }));
    }

    partial void OnSaveDiagnosticLogsChanged(bool value)
    {
        if (isLoading)
        {
            return;
        }

        status.RunAndReport(() => settingsStore.Save(settingsStore.Load() with { SaveDiagnosticLogs = value }));
    }

    private int IndexOf(AppColorScheme scheme)
    {
        for (int index = 0; index < ColorSchemeOptions.Count; index++)
        {
            if (ColorSchemeOptions[index].Scheme == scheme)
            {
                return index;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(scheme), scheme, "Unknown colour scheme.");
    }

    private void ApplyColorScheme(int index)
    {
        if (index < 0 || index >= ColorSchemeOptions.Count)
        {
            return;
        }

        AppColorScheme scheme = ColorSchemeOptions[index].Scheme;
        AppSettings settings = settingsStore.Load();
        if (settings.ColorScheme == scheme)
        {
            return;
        }

        themeService.Apply(scheme);
        settingsStore.Save(settings with { ColorScheme = scheme });
    }

    private void SaveEditorFont(string family, double size)
    {
        status.RunAndReport(() => settingsStore.Save(settingsStore.Load() with { EditorFontFamily = family, EditorFontSize = size }));
    }

    // A number box would coerce an unset zero into its range and write that back as a setting.
    private void SetTabWidthWithoutSaving(int width)
    {
        isLoading = true;
        try
        {
            TabWidth = width;
        }
        finally
        {
            isLoading = false;
        }
    }

    private bool CanClearScriptsFolder()
    {
        return ScriptsFolder is not null;
    }

    [RelayCommand]
    private Task BrowseScriptsFolderAsync()
    {
        return status.RunAndReportAsync(PickScriptsFolderAsync);
    }

    [RelayCommand(CanExecute = nameof(CanClearScriptsFolder))]
    private Task ClearScriptsFolderAsync()
    {
        return status.RunAndReportAsync(() => ChangeScriptsFolderAsync(null));
    }

    [RelayCommand]
    private Task OpenScriptsFolderAsync()
    {
        return status.RunAndReportAsync(scriptsFolderLauncher.OpenAsync);
    }

    [RelayCommand]
    private void DeleteSavedLogs()
    {
        status.RunAndReport(() =>
        {
            appLog.DeleteSavedLogs();
            DeleteLogsDescription = LogsDeletedMessage;
        });
    }

    [RelayCommand]
    private void OpenAbout()
    {
        status.RunAndReport(aboutService.Show);
    }

    [RelayCommand]
    private void ResetShortcut()
    {
        TryRecordShortcut(AppKeyChord.DefaultPicker);
    }

    [RelayCommand]
    private void ResetEditorFontFamily()
    {
        SetEditorFontFamily(AppEditorFont.DefaultFamily);
    }

    [RelayCommand]
    private void ResetEditorFontSize()
    {
        EditorFontSize = AppEditorFont.DefaultSize;
    }

    [RelayCommand]
    private void ResetTabWidth()
    {
        TabWidth = AppTabLayout.DefaultWidth;
    }

    private async Task PickScriptsFolderAsync()
    {
        string? folder = await folderPicker.PickFolderAsync();
        if (folder is null)
        {
            return;
        }

        await ChangeScriptsFolderAsync(folder);
    }

    private async Task ChangeScriptsFolderAsync(string? folder)
    {
        settingsStore.Save(settingsStore.Load() with { UserScriptsFolder = folder });
        ScriptsFolder = folder;
        await scriptManager.ReloadAsync();
    }
}
