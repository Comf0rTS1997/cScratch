using System.Globalization;
using System.Reflection;

namespace cScratch.Tests.Privacy;

/// <summary>Locates the repository and the app build output relative to the test assembly.</summary>
internal static class PrivacyRepository
{
    private const string SolutionFileName = "cScratch.slnx";
    private const string SourceFolderName = "src";
    private const string AppProjectFolderName = "cScratch";
    private const string BinFolderName = "bin";
    private const string AppAssemblyFileName = "cScratch.dll";
    private const string RootNotFoundFormat = "Could not find {0} above {1}.";
    private const string ConfigurationMissingMessage = "The test assembly carries no AssemblyConfigurationAttribute.";

    private static readonly Lazy<string> root = new(FindRoot);

    public static string Root => root.Value;

    public static string SourceFolder => Path.Combine(Root, SourceFolderName);

    /// <summary>Folder searched for app builds that match the test run's configuration.</summary>
    public static string AppBuildFolder => Path.Combine(SourceFolder, AppProjectFolderName, BinFolderName, Configuration);

    /// <summary>Every app assembly built in the test run's configuration, one per runtime identifier.</summary>
    public static IReadOnlyList<string> FindAppAssemblies()
    {
        string folder = AppBuildFolder;
        if (!Directory.Exists(folder))
        {
            return [];
        }

        return Directory.GetFiles(folder, AppAssemblyFileName, SearchOption.AllDirectories);
    }

    public static string Relative(string path)
    {
        return Path.GetRelativePath(Root, path);
    }

    private static string Configuration =>
        typeof(PrivacyRepository).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration
        ?? throw new InvalidOperationException(ConfigurationMissingMessage);

    private static string FindRoot()
    {
        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, RootNotFoundFormat, SolutionFileName, AppContext.BaseDirectory));
    }
}
