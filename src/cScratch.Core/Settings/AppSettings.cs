using System.Text.Json.Serialization;

namespace cScratch.Core.Settings;

public sealed record AppSettings(
    string? UserScriptsFolder,
    AppColorScheme ColorScheme,
    AppWindowPlacement? WindowPlacement,
    AppKeyChord PickerShortcut,
    bool ShowLineNumbers,
    bool IsWorkbenchOpen,
    double WorkbenchWidth,
    bool WordWrap,
    bool SaveDiagnosticLogs,
    bool RememberWindowLayout,
    string EditorFontFamily,
    double EditorFontSize,
    bool ShowInvisibles,
    int TabWidth,
    bool AlignTabsToTabStops)
{
    public const double DefaultWorkbenchWidth = 420;

    public static AppSettings Default { get; } = new();

    // The JSON reader uses this so a file written before a setting existed keeps that setting's default.
    [JsonConstructor]
    private AppSettings()
        : this(null, AppColorScheme.System, null, AppKeyChord.DefaultPicker, false, false, DefaultWorkbenchWidth, true, false, false, AppEditorFont.DefaultFamily, AppEditorFont.DefaultSize, false, AppTabLayout.DefaultWidth, false)
    {
    }
}
