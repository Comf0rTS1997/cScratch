using cScratch.Core.Scripting;

namespace cScratch.Tests.Privacy;

/// <summary>Our assemblies that the metadata audits read: the core library and every app build in the test configuration.</summary>
internal static class PrivacyAuditTargets
{
    private const string LocationSeparator = ": ";
    private const string StaleEntryFinding = " allowlist entry is no longer used: ";

    public static string CoreAssembly => typeof(Script).Assembly.Location;

    public static IReadOnlyList<string> AppAssemblies => PrivacyRepository.FindAppAssemblies();

    public static IReadOnlyList<string> All => [CoreAssembly, .. AppAssemblies];

    /// <summary>Runs an audit over the given assemblies and prefixes each finding with the assembly's location.</summary>
    public static IReadOnlyList<string> Audit(IEnumerable<string> assemblies, Func<string, IEnumerable<string>> audit)
    {
        return assemblies.SelectMany(path => audit(path).Select(finding => PrivacyRepository.Relative(path) + LocationSeparator + finding)).ToList();
    }

    /// <summary>Lists allowlist entries that no scanned assembly uses any more, so allowlists cannot quietly grow stale.</summary>
    public static IReadOnlyList<string> FindStaleEntries(IEnumerable<string> allowlist, IEnumerable<string> used, string kind)
    {
        HashSet<string> usedSet = new(used, StringComparer.Ordinal);
        return allowlist.Where(entry => !usedSet.Contains(entry)).Select(entry => kind + StaleEntryFinding + entry).ToList();
    }
}
