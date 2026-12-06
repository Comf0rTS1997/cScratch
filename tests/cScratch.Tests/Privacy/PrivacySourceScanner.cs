using System.Globalization;
using System.Text.RegularExpressions;

namespace cScratch.Tests.Privacy;

/// <summary>Finds web addresses in source and content files, allowing only XAML namespaces and attribution comments.</summary>
internal static class PrivacySourceScanner
{
    public const string CSharpExtension = ".cs";
    public const string XamlExtension = ".xaml";

    private const string AllFilesPrefix = "*";
    private const string LineCommentPrefix = "//";
    private const string FindingFormat = "{0}:{1}: {2}";

    // The SVG namespace is an XML identifier that is never fetched, and the barcode tool writes it into every SVG.
    private const string SvgNamespace = "http://www.w3.org/2000/svg";

    private static readonly Regex webAddress = new("https?://", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex xmlNamespaceDeclaration = new("""\bxmlns(:[\w.-]+)?\s*=\s*("[^"]*"|'[^']*')""", RegexOptions.CultureInvariant);
    private static readonly Regex svgNamespace = new(Regex.Escape(SvgNamespace) + @"(?![\w./#?%-])", RegexOptions.CultureInvariant);
    private static readonly string[] attributionMarkers = ["Ported from", "Adapted from", "Based on", "Copyright"];
    private static readonly string[] buildFolderNames = ["bin", "obj"];

    /// <summary>C# lines may carry a link only inside a line comment that credits the original work.</summary>
    public static IReadOnlyList<string> ScanCSharp(string folder)
    {
        return Scan(folder, CSharpExtension, RemoveAllowedCSharp);
    }

    /// <summary>XAML may use web addresses only as xmlns identifiers, which are never fetched.</summary>
    public static IReadOnlyList<string> ScanXaml(string folder)
    {
        return Scan(folder, XamlExtension, line => xmlNamespaceDeclaration.Replace(line, string.Empty));
    }

    /// <summary>Whether a C# line holds a web address that no allowance covers.</summary>
    public static bool IsFlaggedCSharpLine(string line)
    {
        return webAddress.IsMatch(RemoveAllowedCSharp(line));
    }

    private static List<string> Scan(string folder, string extension, Func<string, string> removeAllowed)
    {
        List<string> findings = [];
        foreach (string path in EnumerateFiles(folder, extension))
        {
            string[] lines = File.ReadAllLines(path);
            for (int index = 0; index < lines.Length; index++)
            {
                if (webAddress.IsMatch(removeAllowed(lines[index])))
                {
                    string location = PrivacyRepository.Relative(path);
                    findings.Add(string.Format(CultureInfo.InvariantCulture, FindingFormat, location, index + 1, lines[index].Trim()));
                }
            }
        }

        return findings;
    }

    private static string RemoveAllowedCSharp(string line)
    {
        return svgNamespace.Replace(RemoveAttributionComment(line), string.Empty);
    }

    private static string RemoveAttributionComment(string line)
    {
        string trimmed = line.TrimStart();
        bool isAttribution = trimmed.StartsWith(LineCommentPrefix, StringComparison.Ordinal)
            && attributionMarkers.Any(marker => trimmed.Contains(marker, StringComparison.Ordinal));
        return isAttribution ? string.Empty : line;
    }

    private static IEnumerable<string> EnumerateFiles(string folder, string extension)
    {
        return Directory.EnumerateFiles(folder, AllFilesPrefix + extension, SearchOption.AllDirectories)
            .Where(path => string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase))
            .Where(path => !IsBuildOutput(folder, path))
            .Order(StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsBuildOutput(string folder, string path)
    {
        string[] segments = Path.GetRelativePath(folder, path).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return segments.Any(segment => buildFolderNames.Contains(segment, StringComparer.OrdinalIgnoreCase));
    }
}
