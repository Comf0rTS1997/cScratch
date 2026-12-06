using System.Globalization;
using System.Reflection;
using cScratch.Core.Settings;
using cScratch.Core.Tools.Barcodes;
using cScratch.Tests.Privacy;

namespace cScratch.Tests.Settings;

/// <summary>Reaches pure app logic through the built app assembly, because the test project cannot reference the Windows-only app project.</summary>
internal static class SettingsAppAssembly
{
    private const string ValidatorTypeName = "cScratch.Settings.SettingsShortcutValidator";
    private const string ValidateMethodName = "Validate";
    private const string ScalerTypeName = "cScratch.Images.ImageReadPixelScaler";
    private const string FitWithinMethodName = "FitWithin";
    private const string FitPixelCountMethodName = "FitPixelCount";
    private const string CompositorTypeName = "cScratch.Images.ImageReadPixelCompositor";
    private const string OverWhiteMethodName = "OverWhite";
    private const string AboutInfoTypeName = "cScratch.Settings.AboutAppInfo";
    private const string TrimBuildMetadataMethodName = "TrimBuildMetadata";
    private const string NoticeParserTypeName = "cScratch.Settings.AboutNoticeParser";
    private const string ParseNoticesMethodName = "Parse";
    private const string NormalizeLicenceMethodName = "NormalizeLicence";
    private const string NotBuiltFormat = "Skipped: no cScratch.dll under {0}; build src\\cScratch\\cScratch.csproj in the same configuration.";
    private const string StaleBuildFormat = "Skipped: the app build under {0} does not contain {1} yet; rebuild src\\cScratch\\cScratch.csproj.";

    private static readonly string[] requiredTypeNames = [ValidatorTypeName, ScalerTypeName, CompositorTypeName, AboutInfoTypeName, NoticeParserTypeName];
    private static readonly Lazy<Assembly?> appAssembly = new(Load);

    /// <summary>Returns why the tests must skip, or null when the assembly holds every type they need.</summary>
    public static string? FindSkipReason()
    {
        string folder = PrivacyRepository.Relative(PrivacyRepository.AppBuildFolder);
        Assembly? assembly = appAssembly.Value;
        if (assembly is null)
        {
            return string.Format(CultureInfo.InvariantCulture, NotBuiltFormat, folder);
        }

        string? missing = requiredTypeNames.FirstOrDefault(name => assembly.GetType(name) is null);
        return missing is null ? null : string.Format(CultureInfo.InvariantCulture, StaleBuildFormat, folder, missing);
    }

    public static Func<AppKeyChord, string?> LoadValidator()
    {
        return GetStaticMethod(ValidatorTypeName, ValidateMethodName).CreateDelegate<Func<AppKeyChord, string?>>();
    }

    public static Func<BarcodeImage, int, BarcodeImage> LoadFitWithin()
    {
        return GetStaticMethod(ScalerTypeName, FitWithinMethodName).CreateDelegate<Func<BarcodeImage, int, BarcodeImage>>();
    }

    public static Func<int, int, long, (int Width, int Height)> LoadFitPixelCount()
    {
        return GetStaticMethod(ScalerTypeName, FitPixelCountMethodName).CreateDelegate<Func<int, int, long, (int Width, int Height)>>();
    }

    public static Func<BarcodeImage, BarcodeImage> LoadOverWhite()
    {
        return GetStaticMethod(CompositorTypeName, OverWhiteMethodName).CreateDelegate<Func<BarcodeImage, BarcodeImage>>();
    }

    public static Func<string, string> LoadTrimBuildMetadata()
    {
        return GetStaticMethod(AboutInfoTypeName, TrimBuildMetadataMethodName).CreateDelegate<Func<string, string>>();
    }

    public static Func<string, object> LoadParseNotices()
    {
        return GetStaticMethod(NoticeParserTypeName, ParseNoticesMethodName).CreateDelegate<Func<string, object>>();
    }

    public static Func<string, string> LoadNormalizeLicence()
    {
        return GetStaticMethod(NoticeParserTypeName, NormalizeLicenceMethodName).CreateDelegate<Func<string, string>>();
    }

    private static Assembly? Load()
    {
        string? path = PrivacyRepository.FindAppAssemblies()
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
        return path is null ? null : Assembly.LoadFrom(path);
    }

    private static MethodInfo GetStaticMethod(string typeName, string methodName)
    {
        Assembly assembly = appAssembly.Value ?? throw new InvalidOperationException("The app assembly is not built.");
        Type type = assembly.GetType(typeName, true) ?? throw new InvalidOperationException(typeName + " is missing.");
        return type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static)
            ?? throw new InvalidOperationException(typeName + "." + methodName + " is missing.");
    }
}
