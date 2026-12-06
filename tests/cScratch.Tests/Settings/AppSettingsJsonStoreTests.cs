using cScratch.Core.Settings;

namespace cScratch.Tests.Settings;

public sealed class AppSettingsJsonStoreTests : IDisposable
{
    private const string TempDirectoryPrefix = "cScratch.Tests.";
    private const string NestedFolderName = "nested";
    private const string SettingsFileName = "settings.json";
    private const string TempFileSuffix = ".tmp";
    private const string CorruptJson = "{ \"colorScheme\": ";
    private const string UnknownEnumJson = "{ \"colorScheme\": \"Sepia\" }";
    private const string UndefinedIntegerEnumJson = "{ \"colorScheme\": 7 }";
    private const string DefinedIntegerEnumJson = "{ \"colorScheme\": 1 }";
    private const string UndefinedNumericStringEnumJson = "{ \"colorScheme\": \"7\" }";
    private const string NullJson = "null";
    private const string DarkSchemeJsonFragment = "\"Dark\"";
    private const string ShortcutJsonFragment = "\"Ctrl+Shift+K\"";
    private const string ScriptsFolder = @"C:\Scripts";
    private const string OlderFileJson = "{ \"userScriptsFolder\": \"C:\\\\Scripts\", \"colorScheme\": \"Dark\" }";
    private const string NoShortcutJson = "{ \"colorScheme\": \"Dark\", \"showLineNumbers\": true }";
    private const string PartialWorkbenchJson = "{ \"isWorkbenchOpen\": true }";
    private const double CustomWorkbenchWidth = 515.5;
    private const string CustomFontFamily = "Courier New";
    private const double CustomFontSize = 18;
    private const string FontSizeKey = "editorFontSize";
    private const string FontFamilyKey = "editorFontFamily";
    private const int CustomTabWidth = 8;
    private const string TabWidthKey = "tabWidth";
    private const string AlignTabsKey = "alignTabsToTabStops";
    private const string RetiredEditorEngineKey = "editorEngine";

    private static readonly AppSettings sampleSettings = new(
        ScriptsFolder,
        AppColorScheme.Dark,
        new AppWindowPlacement(10, 20, 800, 600),
        new AppKeyChord(AppKeyModifiers.Control | AppKeyModifiers.Shift, "K"),
        true,
        true,
        CustomWorkbenchWidth,
        false,
        true,
        true,
        CustomFontFamily,
        CustomFontSize,
        true,
        CustomTabWidth,
        true);

    private readonly string tempDirectory;
    private readonly string settingsPath;

    public AppSettingsJsonStoreTests()
    {
        tempDirectory = Path.Combine(Path.GetTempPath(), TempDirectoryPrefix + Guid.NewGuid().ToString("N"));
        settingsPath = Path.Combine(tempDirectory, NestedFolderName, SettingsFileName);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempDirectory))
        {
            Directory.Delete(tempDirectory, true);
        }
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefault()
    {
        AppSettingsJsonStore store = new(settingsPath);

        AppSettings loaded = store.Load();

        Assert.Equal(AppSettings.Default, loaded);
        Assert.False(File.Exists(settingsPath));
    }

    [Fact]
    public void Save_ThenLoad_RoundTripsAllValues()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(sampleSettings);
        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(sampleSettings, loaded);
    }

    [Fact]
    public void Save_MissingDirectory_CreatesItAndLeavesNoTempFile()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(sampleSettings);

        string directory = Path.GetDirectoryName(settingsPath)!;
        Assert.True(File.Exists(settingsPath));
        Assert.Equal([settingsPath], Directory.GetFiles(directory));
    }

    [Fact]
    public void Save_WritesEnumsAsStrings()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(sampleSettings);

        Assert.Contains(DarkSchemeJsonFragment, File.ReadAllText(settingsPath));
    }

    [Fact]
    public void Save_WritesShortcutAsDisplayString()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(sampleSettings);

        Assert.Contains(ShortcutJsonFragment, File.ReadAllText(settingsPath));
    }

    [Fact]
    public void Load_OlderFileMissingNewFields_UsesDefaultsForThem()
    {
        WriteSettingsFile(OlderFileJson);

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(AppSettings.Default with { UserScriptsFolder = ScriptsFolder, ColorScheme = AppColorScheme.Dark }, loaded);

    }

    [Fact]
    public void Load_FileMissingWorkbenchWidth_UsesDefaultWidth()
    {
        WriteSettingsFile(PartialWorkbenchJson);

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.True(loaded.IsWorkbenchOpen);
        Assert.Equal(AppSettings.DefaultWorkbenchWidth, loaded.WorkbenchWidth);
    }

    [Fact]
    public void Load_OlderFileMissingWordWrap_WrapsByDefault()
    {
        WriteSettingsFile(PartialWorkbenchJson);

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.True(loaded.WordWrap);
    }

    [Fact]
    public void SaveThenLoad_WordWrapOff_RoundTrips()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(AppSettings.Default with { WordWrap = false });

        Assert.False(store.Load().WordWrap);
    }

    [Fact]
    public void Default_ShowInvisiblesIsOff()
    {
        Assert.False(AppSettings.Default.ShowInvisibles);
    }

    [Fact]
    public void Load_OlderFileMissingShowInvisibles_KeepsThemOffAndOtherValues()
    {
        WriteSettingsFile(OlderFileJson);

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.False(loaded.ShowInvisibles);
        Assert.Equal(AppColorScheme.Dark, loaded.ColorScheme);
    }

    [Fact]
    public void SaveThenLoad_ShowInvisiblesOn_RoundTrips()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(AppSettings.Default with { ShowInvisibles = true });

        Assert.True(store.Load().ShowInvisibles);
        Assert.Contains("\"showInvisibles\": true", File.ReadAllText(settingsPath), StringComparison.Ordinal);
    }

    [Fact]
    public void Load_ShowInvisiblesFileValue_IsRead()
    {
        WriteSettingsFile("{ \"showInvisibles\": true }");

        Assert.True(new AppSettingsJsonStore(settingsPath).Load().ShowInvisibles);
    }

    [Fact]
    public void Load_FileMissingShortcut_KeepsOtherValuesAndDefaultShortcut()
    {
        WriteSettingsFile(NoShortcutJson);

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(AppKeyChord.DefaultPicker, loaded.PickerShortcut);
        Assert.Equal(AppColorScheme.Dark, loaded.ColorScheme);
        Assert.True(loaded.ShowLineNumbers);
    }

    [Theory]
    [InlineData("\"Ctrl+\"")]
    [InlineData("\"Hyper+K\"")]
    [InlineData("\"\"")]
    [InlineData("\"Ctrl\"")]
    [InlineData("7")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("{ \"key\": \"K\" }")]
    [InlineData("[\"Ctrl+K\"]")]
    public void Load_UnparseableShortcut_FallsBackToDefaultWithoutCorruptingFile(string shortcutJson)
    {
        WriteSettingsFile("{ \"colorScheme\": \"Light\", \"showLineNumbers\": true, \"pickerShortcut\": " + shortcutJson + ", \"workbenchWidth\": 300 }");

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(AppKeyChord.DefaultPicker, loaded.PickerShortcut);
        Assert.Equal(AppColorScheme.Light, loaded.ColorScheme);
        Assert.True(loaded.ShowLineNumbers);
        Assert.Equal(300, loaded.WorkbenchWidth);
        Assert.True(File.Exists(settingsPath));

    }

    [Fact]
    public void Save_RaisesSavedWithSavedSettings()
    {
        AppSettingsJsonStore store = new(settingsPath);
        AppSettings? raised = null;
        store.Saved += (_, settings) => raised = settings;

        store.Save(sampleSettings);

        Assert.Same(sampleSettings, raised);
    }

    [Fact]
    public void Save_OverwritesExistingFile()
    {
        AppSettingsJsonStore store = new(settingsPath);
        store.Save(sampleSettings);
        AppSettings updated = sampleSettings with { ColorScheme = AppColorScheme.Light, WindowPlacement = null };

        store.Save(updated);

        Assert.Equal(updated, store.Load());
    }

    [Theory]
    [InlineData(CorruptJson)]
    [InlineData(UnknownEnumJson)]
    [InlineData(UndefinedIntegerEnumJson)]
    [InlineData(DefinedIntegerEnumJson)]
    [InlineData(UndefinedNumericStringEnumJson)]
    [InlineData(NullJson)]
    [InlineData("{ \"editorFontSize\": \"huge\" }")]
    [InlineData("{ \"editorFontSize\": null }")]
    [InlineData("{ \"editorFontFamily\": 12 }")]
    [InlineData("{ \"tabWidth\": \"wide\" }")]
    [InlineData("{ \"tabWidth\": null }")]
    [InlineData("{ \"tabWidth\": 4.5 }")]
    [InlineData("{ \"alignTabsToTabStops\": \"maybe\" }")]
    public void Load_CorruptFile_ReturnsDefaultAndLeavesTheFolderUntouched(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
        File.WriteAllText(settingsPath, content);
        string[] before = ListFolder();
        AppSettingsJsonStore store = new(settingsPath);

        AppSettings loaded = store.Load();

        Assert.Equal(AppSettings.Default, loaded);
        Assert.NotNull(store.LoadProblem);
        Assert.Equal(before, ListFolder());
        Assert.Equal(content, File.ReadAllText(settingsPath));
    }

    [Fact]
    public void Load_MissingFile_CreatesNothing()
    {
        AppSettingsJsonStore store = new(settingsPath);

        AppSettings loaded = store.Load();

        Assert.Equal(AppSettings.Default, loaded);
        Assert.Null(store.LoadProblem);
        Assert.False(Directory.Exists(tempDirectory));
    }

    [Fact]
    public void Save_OverCorruptFile_ReplacesItWithTheNewSettings()
    {
        WriteSettingsFile(CorruptJson);
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(AppSettings.Default);

        Assert.Equal(AppSettings.Default, store.Load());
        Assert.Null(store.LoadProblem);
        Assert.Single(ListFolder());
    }

    [Fact]
    public void Save_SettingsEqualToTheStoredOnes_DoesNotWriteAgain()
    {
        AppSettingsJsonStore store = new(settingsPath);
        store.Save(sampleSettings);
        DateTime oldTimestamp = new(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(settingsPath, oldTimestamp);

        store.Save(sampleSettings);

        Assert.Equal(oldTimestamp, File.GetLastWriteTimeUtc(settingsPath));
    }

    [Fact]
    public void Save_SettingsEqualToTheStoredOnes_StillRaisesSaved()
    {
        AppSettingsJsonStore store = new(settingsPath);
        store.Save(sampleSettings);
        int raised = 0;
        store.Saved += (_, _) => raised++;

        store.Save(sampleSettings);

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Save_WhenTheReplaceFails_LeavesNoTempFileBehind()
    {
        // A folder where the file belongs makes the final move fail after the temp file was written.
        Directory.CreateDirectory(settingsPath);
        AppSettingsJsonStore store = new(settingsPath);

        Assert.ThrowsAny<Exception>(() => store.Save(sampleSettings));

        Assert.False(File.Exists(settingsPath + TempFileSuffix));
    }

    [Fact]
    public void Load_OlderFileMissingPrivacyFields_KeepsThemOff()
    {
        WriteSettingsFile(PartialWorkbenchJson);

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.False(loaded.SaveDiagnosticLogs);
        Assert.False(loaded.RememberWindowLayout);
    }

    [Fact]
    public void SaveThenLoad_PrivacyFieldsOn_RoundTrip()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(AppSettings.Default with { SaveDiagnosticLogs = true, RememberWindowLayout = true });

        AppSettings loaded = store.Load();
        Assert.True(loaded.SaveDiagnosticLogs);
        Assert.True(loaded.RememberWindowLayout);
    }

    [Fact]
    public void Load_OlderFileMissingEditorFont_UsesTheDefaultFont()
    {
        WriteSettingsFile(PartialWorkbenchJson);

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(AppEditorFont.DefaultFamily, loaded.EditorFontFamily);
        Assert.Equal(AppEditorFont.DefaultSize, loaded.EditorFontSize);
    }

    [Fact]
    public void SaveThenLoad_EditorFont_RoundTrips()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(AppSettings.Default with { EditorFontFamily = CustomFontFamily, EditorFontSize = CustomFontSize });

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();
        Assert.Equal(CustomFontFamily, loaded.EditorFontFamily);
        Assert.Equal(CustomFontSize, loaded.EditorFontSize);
    }

    [Fact]
    public void Save_WritesEditorFontUnderCamelCaseNames()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(sampleSettings);

        string json = File.ReadAllText(settingsPath);
        Assert.Contains("\"" + FontFamilyKey + "\": \"" + CustomFontFamily + "\"", json);
        Assert.Contains("\"" + FontSizeKey + "\": 18", json);
    }

    [Theory]
    [InlineData("1000", AppEditorFont.MaxSize)]
    [InlineData("48.5", AppEditorFont.MaxSize)]
    [InlineData("7.9", AppEditorFont.MinSize)]
    [InlineData("0", AppEditorFont.MinSize)]
    [InlineData("-12", AppEditorFont.MinSize)]
    [InlineData("12.34", 12.3)]
    [InlineData("\"20\"", 20)]
    public void Load_EditorFontSizeOutOfRange_IsClampedWithoutTouchingTheFile(string sizeJson, double expected)
    {
        string content = "{ \"showLineNumbers\": true, \"" + FontSizeKey + "\": " + sizeJson + " }";
        WriteSettingsFile(content);

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(expected, loaded.EditorFontSize);
        Assert.True(loaded.ShowLineNumbers);
        Assert.Equal(content, File.ReadAllText(settingsPath));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    [InlineData("\"C:\\\\Fonts\\\\Mine.ttf\"")]
    [InlineData("\"https://example.com/font.ttf#Mine\"")]
    [InlineData("\"Mine\\u0000Font\"")]
    public void Load_EditorFontFamilyBlankOrUnsafe_UsesTheDefaultFamily(string familyJson)
    {
        WriteSettingsFile("{ \"" + FontFamilyKey + "\": " + familyJson + ", \"" + FontSizeKey + "\": 20 }");

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(AppEditorFont.DefaultFamily, loaded.EditorFontFamily);
        Assert.Equal(20, loaded.EditorFontSize);
    }

    [Fact]
    public void Load_EditorFontFamilyWithSpaces_IsTrimmed()
    {
        WriteSettingsFile("{ \"" + FontFamilyKey + "\": \"  Lucida Console \" }");

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal("Lucida Console", loaded.EditorFontFamily);
    }

    [Fact]
    public void Default_TabsAreFixedWidthOfFourSpaces()
    {
        Assert.Equal(AppTabLayout.DefaultWidth, AppSettings.Default.TabWidth);
        Assert.Equal(4, AppSettings.Default.TabWidth);
        Assert.False(AppSettings.Default.AlignTabsToTabStops);
    }

    [Fact]
    public void Load_OlderFileMissingTabSettings_UsesTheirDefaultsAndKeepsEverythingElse()
    {
        WriteSettingsFile("{ \"colorScheme\": \"Dark\", \"showInvisibles\": true, \"showLineNumbers\": true }");

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(AppTabLayout.DefaultWidth, loaded.TabWidth);
        Assert.False(loaded.AlignTabsToTabStops);
        Assert.True(loaded.ShowInvisibles);
        Assert.True(loaded.ShowLineNumbers);
        Assert.Equal(AppColorScheme.Dark, loaded.ColorScheme);
    }

    [Fact]
    public void Load_FileWithOnlyTabSettings_KeepsShowInvisiblesAndTheRestAtTheirDefaults()
    {
        WriteSettingsFile("{ \"" + TabWidthKey + "\": 6, \"" + AlignTabsKey + "\": true }");

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(AppSettings.Default with { TabWidth = 6, AlignTabsToTabStops = true }, loaded);
    }

    [Fact]
    public void SaveThenLoad_TabSettings_RoundTrip()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(AppSettings.Default with { TabWidth = CustomTabWidth, AlignTabsToTabStops = true });

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();
        Assert.Equal(CustomTabWidth, loaded.TabWidth);
        Assert.True(loaded.AlignTabsToTabStops);
    }

    [Fact]
    public void Save_WritesTabSettingsUnderCamelCaseNames()
    {
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(sampleSettings);

        string json = File.ReadAllText(settingsPath);
        Assert.Contains("\"" + TabWidthKey + "\": " + CustomTabWidth, json, StringComparison.Ordinal);
        Assert.Contains("\"" + AlignTabsKey + "\": true", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Save_TabSettings_LeaveShowInvisiblesAndTheFontAlone()
    {
        AppSettingsJsonStore store = new(settingsPath);
        store.Save(AppSettings.Default with { ShowInvisibles = true, EditorFontSize = CustomFontSize });

        store.Save(store.Load() with { TabWidth = 2, AlignTabsToTabStops = true });

        AppSettings loaded = store.Load();
        Assert.True(loaded.ShowInvisibles);
        Assert.Equal(CustomFontSize, loaded.EditorFontSize);
        Assert.Equal(2, loaded.TabWidth);
    }

    [Theory]
    [InlineData("1000", AppTabLayout.MaxWidth)]
    [InlineData("17", AppTabLayout.MaxWidth)]
    [InlineData("0", AppTabLayout.MinWidth)]
    [InlineData("-8", AppTabLayout.MinWidth)]
    [InlineData("\"12\"", 12)]
    [InlineData("1", 1)]
    [InlineData("16", 16)]
    public void Load_TabWidthOutOfRange_IsClampedWithoutTouchingTheFile(string widthJson, int expected)
    {
        string content = "{ \"showInvisibles\": true, \"" + TabWidthKey + "\": " + widthJson + " }";
        WriteSettingsFile(content);

        AppSettings loaded = new AppSettingsJsonStore(settingsPath).Load();

        Assert.Equal(expected, loaded.TabWidth);
        Assert.True(loaded.ShowInvisibles);
        Assert.Equal(content, File.ReadAllText(settingsPath));
    }

    [Theory]
    [InlineData("Classic")]
    [InlineData("Canvas")]
    public void Load_FileFromAnOlderVersionWithAnEditorEngine_LoadsAndKeepsTheOtherSettings(string engine)
    {
        string content = "{ \"colorScheme\": \"Dark\", \"showInvisibles\": true, \"" + RetiredEditorEngineKey + "\": \"" + engine + "\", \"tabWidth\": 6 }";
        WriteSettingsFile(content);
        AppSettingsJsonStore store = new(settingsPath);

        AppSettings loaded = store.Load();

        Assert.Equal(AppSettings.Default with { ColorScheme = AppColorScheme.Dark, ShowInvisibles = true, TabWidth = 6 }, loaded);
        Assert.Null(store.LoadProblem);
        Assert.Equal(content, File.ReadAllText(settingsPath));
    }

    [Fact]
    public void Save_AfterLoadingAFileWithAnEditorEngine_DropsTheEngineAndKeepsTheOtherSettings()
    {
        WriteSettingsFile("{ \"colorScheme\": \"Dark\", \"" + RetiredEditorEngineKey + "\": \"Canvas\" }");
        AppSettingsJsonStore store = new(settingsPath);

        store.Save(store.Load() with { ShowInvisibles = true });

        string json = File.ReadAllText(settingsPath);
        Assert.DoesNotContain(RetiredEditorEngineKey, json, StringComparison.Ordinal);
        Assert.Equal(AppSettings.Default with { ColorScheme = AppColorScheme.Dark, ShowInvisibles = true }, store.Load());
    }

    private string[] ListFolder()
    {
        return Directory.GetFileSystemEntries(Path.GetDirectoryName(settingsPath)!).Order().ToArray();
    }

    private void WriteSettingsFile(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
        File.WriteAllText(settingsPath, content);
    }
}
