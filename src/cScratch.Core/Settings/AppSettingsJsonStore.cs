using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace cScratch.Core.Settings;

/// <summary>Persists settings as JSON at a path chosen by the composition root; only Save ever writes.</summary>
public sealed class AppSettingsJsonStore : IAppSettingsStore
{
    private const string TempFileSuffix = ".tmp";
    private const string UnreadableProblem = "The settings file could not be read, so the defaults are used until the next save replaces it.";

    // Integers are refused because any int casts to an enum, so "colorScheme": 7 would load as an undefined scheme.
    // The relaxed encoder keeps shortcuts such as Ctrl+K readable instead of escaping the plus sign.
    private static readonly JsonSerializerOptions serializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) }
    };

    private readonly string filePath;
    private readonly Lock fileGate = new();

    public AppSettingsJsonStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        this.filePath = Path.GetFullPath(filePath);
    }

    public event EventHandler<AppSettings>? Saved;

    /// <summary>Set by Load when the file exists but cannot be used, so the caller can keep the news in memory; null otherwise.</summary>
    public string? LoadProblem { get; private set; }

    /// <summary>Reads the file or returns the defaults; it never writes, moves or deletes anything, even for a damaged file.</summary>
    public AppSettings Load()
    {
        lock (fileGate)
        {
            return TryReadStored() ?? AppSettings.Default;
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        string json = JsonSerializer.Serialize(settings, serializerOptions);
        lock (fileGate)
        {
            // Nothing changed, so nothing is written; a damaged or missing file reads as null and is always replaced.
            if (!Equals(TryReadStored(), settings))
            {
                Write(json);
            }
        }

        Saved?.Invoke(this, settings);
    }

    private static bool IsValid(AppSettings settings)
    {
        return Enum.IsDefined(settings.ColorScheme);
    }

    // A shortcut that does not parse reads as null; losing only that setting beats discarding the whole file.
    private static AppSettings WithShortcutFallback(AppSettings settings)
    {
        return settings.PickerShortcut is null ? settings with { PickerShortcut = AppKeyChord.DefaultPicker } : settings;
    }

    // A font that is blank, unsafe or out of range is corrected here, so every reader gets a usable one.
    private static AppSettings WithEditorFontFallback(AppSettings settings)
    {
        string family = AppEditorFont.NormalizeFamily(settings.EditorFontFamily);
        double size = AppEditorFont.ClampSize(settings.EditorFontSize);
        if (family == settings.EditorFontFamily && size == settings.EditorFontSize)
        {
            return settings;
        }

        return settings with { EditorFontFamily = family, EditorFontSize = size };
    }

    // A tab width outside the supported range is corrected here, so every reader gets a usable one.
    private static AppSettings WithTabWidthFallback(AppSettings settings)
    {
        int width = AppTabLayout.ClampWidth(settings.TabWidth);
        return width == settings.TabWidth ? settings : settings with { TabWidth = width };
    }

    private static AppSettings? TryDeserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(json, serializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private AppSettings? TryReadStored()
    {
        LoadProblem = null;
        if (!File.Exists(filePath))
        {
            return null;
        }

        AppSettings? settings = TryDeserialize(File.ReadAllText(filePath));
        if (settings is null || !IsValid(settings))
        {
            LoadProblem = UnreadableProblem;
            return null;
        }

        return WithTabWidthFallback(WithEditorFontFallback(WithShortcutFallback(settings)));
    }

    // Write beside the target and swap in, so a crash mid-write never leaves a truncated file, and never leave the temp file behind.
    private void Write(string json)
    {
        string? directory = Path.GetDirectoryName(filePath);
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = filePath + TempFileSuffix;
        try
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, filePath, true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
