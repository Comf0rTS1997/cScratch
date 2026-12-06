using System.Reflection;

namespace cScratch.Settings;

/// <summary>The name, version and copyright line of the app, read from its assembly.</summary>
public sealed record AboutAppInfo(string Name, string Version, string Copyright)
{
    private const char BuildMetadataSeparator = '+';
    private const string FallbackName = "cScratch";

    public static AboutAppInfo FromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        string name = assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product ?? FallbackName;
        string version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? string.Empty;
        string copyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? string.Empty;
        return new AboutAppInfo(name, TrimBuildMetadata(version), copyright);
    }

    /// <summary>Drops the source revision the SDK appends after a plus sign, which means nothing to a user.</summary>
    public static string TrimBuildMetadata(string version)
    {
        ArgumentNullException.ThrowIfNull(version);
        int separator = version.IndexOf(BuildMetadataSeparator, StringComparison.Ordinal);
        return separator < 0 ? version : version[..separator];
    }
}
