using cScratch.Core.Scripting;
using cScratch.Core.Search;
using cScratch.Core.Settings;
using cScratch.Icons;
using cScratch.Services;
using cScratch.Tools;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.ViewModels;

/// <summary>Port of the original PopoverViewController: the fuzzy picker's query, entries and selection over scripts and native tools.</summary>
public sealed partial class PickerViewModel : ObservableObject
{
    public const double RowHeight = 45;
    public const int MaxVisibleRows = 5;
    public const double ListChromeHeight = 20;
    public const int NoSelection = -1;

    /// <summary>Always opens the picker, whatever shortcut is configured.</summary>
    public static AppKeyChord AlternateShortcut { get; } = new(AppKeyModifiers.Control, "B");

    private const string MissingNameText = "No name";
    private const string MissingDescriptionText = "No description";
    private const string PromptFormat = "Press {0} to get started";
    private const string SearchFailureSource = "Picker search";
    private const string PromptToolTipFormat = "Press {0} or {1} to open the command picker. {1} always works, even when an input method uses {0}.";
    private const string SingleShortcutToolTipFormat = "Press {0} to open the command picker";

    private readonly IScriptManager scriptManager;
    private readonly IScriptRunner scriptRunner;
    private readonly IMetadataSearch search;
    private readonly IReadOnlyList<PickerEntry> toolEntries;
    private readonly IEditorRunGate runGate;
    private readonly IUiDispatcher uiDispatcher;
    private readonly IMotionSettings motionSettings;
    private readonly StatusBarViewModel status;
    private string query = string.Empty;

    public PickerViewModel(
        IScriptManager scriptManager,
        IScriptRunner scriptRunner,
        IMetadataSearch search,
        ToolCatalog toolCatalog,
        IToolRunner toolRunner,
        IEditorRunGate runGate,
        IUiDispatcher uiDispatcher,
        IAppSettingsStore settingsStore,
        IMotionSettings motionSettings,
        StatusBarViewModel status)
    {
        this.scriptManager = scriptManager;
        this.scriptRunner = scriptRunner;
        this.search = search;
        this.runGate = runGate;
        this.uiDispatcher = uiDispatcher;
        this.motionSettings = motionSettings;
        this.status = status;
        toolEntries = [.. toolCatalog.Tools.Select(tool => CreateToolEntry(tool, toolRunner))];
        Results = [];
        SelectedIndex = NoSelection;
        Shortcut = settingsStore.Load().PickerShortcut;
        runGate.Changed += OnRunGateChanged;
        settingsStore.Saved += OnSettingsSaved;
    }

    /// <summary>Raised after the picker became visible so the view can focus the search box.</summary>
    public event EventHandler? Opened;

    /// <summary>Raised after the picker hid itself so focus can return to the editor.</summary>
    public event EventHandler? Closed;

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<PickerEntry> Results { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RunSelectedCommand))]
    public partial int SelectedIndex { get; set; }

    [ObservableProperty]
    public partial double ListHeight { get; private set; }

    /// <summary>The configured shortcut that opens the picker.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShortcutText))]
    [NotifyPropertyChangedFor(nameof(PromptText))]
    [NotifyPropertyChangedFor(nameof(PromptToolTip))]
    public partial AppKeyChord Shortcut { get; private set; }

    /// <summary>The message queue the closed pill shows its messages from.</summary>
    public StatusBarViewModel Status => status;

    public string ShortcutText => Shortcut.ToDisplayString();

    /// <summary>The hint the closed picker shows.</summary>
    public string PromptText => string.Format(PromptFormat, ShortcutText);

    /// <summary>Says that the alternate shortcut also opens the picker, because input methods can take the configured one.</summary>
    public string PromptToolTip
    {
        get
        {
            string alternate = AlternateShortcut.ToDisplayString();
            return Shortcut.Equals(AlternateShortcut)
                ? string.Format(SingleShortcutToolTipFormat, ShortcutText)
                : string.Format(PromptToolTipFormat, ShortcutText, alternate);
        }
    }

    /// <summary>Read live so a change in the Windows settings applies to the next open or close.</summary>
    public bool AreAnimationsEnabled => motionSettings.AreAnimationsEnabled;

    /// <summary>Only user edits search; Open resets the text and lists every operation, which an empty text does too.</summary>
    public string Query
    {
        get => query;
        set
        {
            if (SetProperty(ref query, value))
            {
                ShowResults(Search(value));
            }
        }
    }

    /// <summary>The selected entry, falling back to the first result when nothing is selected.</summary>
    public PickerEntry? SelectedEntry
    {
        get
        {
            if (SelectedIndex == NoSelection)
            {
                return Results.Count > 0 ? Results[0] : null;
            }

            return SelectedIndex >= 0 && SelectedIndex < Results.Count ? Results[SelectedIndex] : null;
        }
    }

    public void Open()
    {
        status.Pause();
        SetProperty(ref query, string.Empty, nameof(Query));
        ShowResults(Search(string.Empty));
        IsOpen = true;
        Opened?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Moves the selection by the offset, clamped to the result range.</summary>
    public void MoveSelection(int offset)
    {
        if (Results.Count == 0)
        {
            return;
        }

        SelectedIndex = Math.Clamp(SelectedIndex + offset, 0, Results.Count - 1);
    }

    /// <summary>Selects the first result and reports whether there was one.</summary>
    public bool SelectFirst()
    {
        if (Results.Count == 0)
        {
            return false;
        }

        SelectedIndex = 0;
        return true;
    }

    public void ClearSelection()
    {
        SelectedIndex = NoSelection;
    }

    private static PickerEntry CreateToolEntry(ToolDefinition tool, IToolRunner toolRunner)
    {
        ScriptMetadata metadata = tool.Metadata;
        return new PickerEntry(
            PickerEntryKind.Tool,
            metadata,
            metadata.Name ?? MissingNameText,
            metadata.Description ?? MissingDescriptionText,
            tool.Glyph,
            () => toolRunner.RunAsync(tool.Kind));
    }

    private static ScriptMetadata MetadataOf(PickerEntry entry)
    {
        return entry.Metadata;
    }

    private static double ComputeListHeight(int resultCount)
    {
        double chrome = resultCount > 0 ? ListChromeHeight : 0;
        return (RowHeight * Math.Min(MaxVisibleRows, resultCount)) + chrome;
    }

    [RelayCommand]
    private void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        status.Resume();
        ShowResults([]);
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private bool CanRunSelected()
    {
        return SelectedEntry is not null && !runGate.IsRunning;
    }

    private bool CanRun(PickerEntry? entry)
    {
        return entry is not null && !runGate.IsRunning;
    }

    [RelayCommand(CanExecute = nameof(CanRunSelected))]
    private void RunSelected()
    {
        PickerEntry? entry = SelectedEntry;
        if (entry is null)
        {
            return;
        }

        RunEntry(entry);
    }

    [RelayCommand(CanExecute = nameof(CanRun))]
    private void Run(PickerEntry? entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        RunEntry(entry);
    }

    private void RunEntry(PickerEntry entry)
    {
        // Close first, so messages held back while the picker was open show before the run adds its own.
        Close();

        // Starting after queued input keeps the triggering key's character and release out of the editor and any tool dialog.
        // RunAndReportAsync reports every failure itself, so the task never faults and needs no observer.
        _ = uiDispatcher.TryPostAfterInput(() => _ = status.RunAndReportAsync(entry.RunAsync));
    }

    private void OnRunGateChanged(object? sender, EventArgs e)
    {
        RunSelectedCommand.NotifyCanExecuteChanged();
        RunCommand.NotifyCanExecuteChanged();
    }

    private void OnSettingsSaved(object? sender, AppSettings settings)
    {
        Shortcut = settings.PickerShortcut;
    }

    private IReadOnlyList<PickerEntry> Search(string text)
    {
        try
        {
            if (text.Length == 0)
            {
                return ListEverything();
            }

            List<PickerEntry> candidates = [.. scriptManager.Scripts.Select(CreateScriptEntry), .. toolEntries];
            return search.Search(candidates, MetadataOf, text);
        }
        catch (Exception exception)
        {
            status.ShowFailure(SearchFailureSource, exception);
            return [];
        }
    }

    // The tools come first in catalog order, then the scripts by name, so an empty search box still offers everything.
    private List<PickerEntry> ListEverything()
    {
        IEnumerable<PickerEntry> scripts = scriptManager.Scripts
            .Select(CreateScriptEntry)
            .OrderBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase);
        return [.. toolEntries, .. scripts];
    }

    private PickerEntry CreateScriptEntry(Script script)
    {
        return new PickerEntry(
            PickerEntryKind.Script,
            script.Metadata,
            script.Metadata.Name ?? MissingNameText,
            script.Metadata.Description ?? MissingDescriptionText,
            ScriptIconGlyphs.ForIcon(script.Metadata.Icon),
            () => scriptRunner.RunAsync(script));
    }

    private void ShowResults(IReadOnlyList<PickerEntry> entries)
    {
        Results = entries;
        SelectedIndex = NoSelection;
        ListHeight = ComputeListHeight(entries.Count);
        RunSelectedCommand.NotifyCanExecuteChanged();
    }
}
