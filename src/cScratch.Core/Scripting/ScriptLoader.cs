using System.Collections.Immutable;
using System.Globalization;
using cScratch.Core.Settings;

namespace cScratch.Core.Scripting;

/// <summary>Reads built-in and user script files into Script objects without evaluating them.</summary>
internal sealed class ScriptLoader
{
    private const string ScriptSearchPattern = "*.js";
    private const string ScriptExtension = ".js";
    private const char DotFilePrefix = '.';
    private const string FolderNotFoundFormat = "Scripts folder not found: {0}";
    private const string UnableToLoadFormat = "Couldn't load {0}: {1}";

    private readonly ScriptPaths paths;
    private readonly IAppSettingsStore settingsStore;

    public ScriptLoader(ScriptPaths paths, IAppSettingsStore settingsStore)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(settingsStore);

        this.paths = paths;
        this.settingsStore = settingsStore;
    }

    /// <summary>Loads built-ins then user scripts; every skipped file or folder is reported as an error.</summary>
    public ImmutableArray<Script> LoadAll(Action<ScriptMessage> report)
    {
        ArgumentNullException.ThrowIfNull(report);

        ImmutableArray<Script>.Builder scripts = ImmutableArray.CreateBuilder<Script>();
        LoadFolder(paths.BuiltInFolder, true, scripts, report);

        string? userFolder = settingsStore.Load().UserScriptsFolder;
        if (!string.IsNullOrWhiteSpace(userFolder))
        {
            LoadFolder(userFolder, false, scripts, report);
        }

        return scripts.ToImmutable();
    }

    private static void LoadFolder(string folder, bool isBuiltIn, ImmutableArray<Script>.Builder scripts, Action<ScriptMessage> report)
    {
        if (!Directory.Exists(folder))
        {
            report(Error(FolderNotFoundFormat, folder));
            return;
        }

        IReadOnlyList<FileInfo>? files = TryListScriptFiles(folder, isBuiltIn, report);
        if (files is null)
        {
            return;
        }

        foreach (FileInfo file in files)
        {
            Script? script = TryLoadScript(file, isBuiltIn, report);
            if (script is not null)
            {
                scripts.Add(script);
            }
        }
    }

    private static IReadOnlyList<FileInfo>? TryListScriptFiles(string folder, bool isBuiltIn, Action<ScriptMessage> report)
    {
        try
        {
            return new DirectoryInfo(folder)
                .EnumerateFiles(ScriptSearchPattern, SearchOption.TopDirectoryOnly)
                .Where(file => string.Equals(file.Extension, ScriptExtension, StringComparison.OrdinalIgnoreCase))
                .Where(file => isBuiltIn || !IsHidden(file))
                .OrderBy(file => file.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            report(Error(UnableToLoadFormat, folder, exception.Message));
            return null;
        }
    }

    private static Script? TryLoadScript(FileInfo file, bool isBuiltIn, Action<ScriptMessage> report)
    {
        try
        {
            string code = File.ReadAllText(file.FullName);
            ScriptMetadata metadata = ScriptMetadataParser.Parse(code);
            return new Script(metadata, code, file.FullName, isBuiltIn);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException)
        {
            report(Error(UnableToLoadFormat, file.Name, exception.Message));
            return null;
        }
    }

    // Dot files count as hidden too, as on macOS where the original user folders come from.
    private static bool IsHidden(FileInfo file)
    {
        return file.Attributes.HasFlag(FileAttributes.Hidden) || file.Name.StartsWith(DotFilePrefix);
    }

    private static ScriptMessage Error(string format, params object[] arguments)
    {
        return new ScriptMessage(ScriptMessageKind.Error, string.Format(CultureInfo.InvariantCulture, format, arguments));
    }
}
