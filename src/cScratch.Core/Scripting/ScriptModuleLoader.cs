using System.Globalization;

namespace cScratch.Core.Scripting;

/// <summary>Resolves, reads and wraps require() targets following the original module rules.</summary>
internal sealed class ScriptModuleLoader
{
    private const string ModuleReadErrorFormat = "Couldn't read module {0}: {1}";
    private const string BuiltInPrefix = "@cscratch/";
    private const string ModuleExtension = ".js";
    private const string LibraryFolderName = "lib";
    private const string WrapperPrefix =
        "(function() { var module = { exports: {} }; const moduleWrapper = (function (exports, module) {\n";
    private const string WrapperSuffix =
        "\n}).apply(module.exports, [module.exports, module]); return module.exports; })();";

    private static readonly char[] invalidPathChars = Path.GetInvalidPathChars();

    private readonly string libraryFolder;

    public ScriptModuleLoader(string builtInFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(builtInFolder);
        libraryFolder = Path.GetFullPath(Path.Combine(builtInFolder, LibraryFolderName));
    }

    /// <summary>Returns the module file the script may load, or null when the path is not allowed.</summary>
    public string? Resolve(Script script, string path)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(path);

        if (path.IndexOfAny(invalidPathChars) >= 0)
        {
            return null;
        }

        string modulePath = path.EndsWith(ModuleExtension, StringComparison.Ordinal) ? path : path + ModuleExtension;
        if (modulePath.StartsWith(BuiltInPrefix, StringComparison.Ordinal))
        {
            return ResolveInside(libraryFolder, modulePath[BuiltInPrefix.Length..]);
        }

        // Built-in scripts may not import user code.
        if (script.IsBuiltIn)
        {
            return null;
        }

        string? userFolder = Path.GetDirectoryName(Path.GetFullPath(script.FilePath));
        return userFolder is null ? null : ResolveInside(userFolder, modulePath);
    }

    /// <summary>Returns the wrapped source of the module the script may load, or null when it is not allowed or missing.</summary>
    public string? Load(Script script, string path)
    {
        string? modulePath = Resolve(script, path);
        if (modulePath is null || !File.Exists(modulePath))
        {
            return null;
        }

        return Wrap(ReadModule(modulePath));
    }

    /// <summary>Wraps module source so module.exports becomes the completion value, exactly as the original does.</summary>
    public static string Wrap(string code)
    {
        ArgumentNullException.ThrowIfNull(code);
        return WrapperPrefix + code + WrapperSuffix;
    }

    // Reaches the calling script as a catchable Error; no inner exception because ClearScript shows scripts the innermost message.
    private static string ReadModule(string modulePath)
    {
        try
        {
            return File.ReadAllText(modulePath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            string message = string.Format(CultureInfo.InvariantCulture, ModuleReadErrorFormat, Path.GetFileName(modulePath), exception.Message);
            throw new ScriptRunException(message);
        }
    }

    private static string? ResolveInside(string folder, string relativePath)
    {
        string fullFolder = Path.GetFullPath(folder);
        string root = Path.EndsInDirectorySeparator(fullFolder) ? fullFolder : fullFolder + Path.DirectorySeparatorChar;
        string candidate = Path.GetFullPath(Path.Combine(root, relativePath));
        return candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? candidate : null;
    }
}
