namespace cScratch.Tests.Privacy;

/// <summary>Only the listed types may write, move or delete anything on disk or in the registry; each runs only when the user asked.</summary>
public sealed class PrivacyDiskWriteAuditTests
{
    private const string AllowlistKind = "Disk-write";
    private const string SinkFinding = "writes through ";

    private static readonly Dictionary<string, string> allowedWriters = new(StringComparer.Ordinal)
    {
        ["cScratch.Core.Settings.AppSettingsJsonStore"] = "Writes settings.json only on a user-initiated save.",
        ["cScratch.Services.AppLog"] = "Writes and deletes diagnostic logs only while Save diagnostic logs is on or on Delete saved logs.",
        ["cScratch.Services.StartupTrace"] = "Writes the startup trace only while Save diagnostic logs is on.",
        ["cScratch.Tools.ToolFileSaver"] = "Writes the PNG the user picked in the Save PNG dialog."
    };

    [Fact]
    public void CoreAssembly_WritesOnlyFromAllowedTypes()
    {
        PrivacyAssert.NoFindings(PrivacyAuditTargets.Audit([PrivacyAuditTargets.CoreAssembly], FindUnallowedWrites));
    }

    [PrivacyArtifactFact(PrivacyArtifact.AppBuild)]
    public void AppAssembly_WritesOnlyFromAllowedTypes()
    {
        PrivacyAssert.NoFindings(PrivacyAuditTargets.Audit(PrivacyAuditTargets.AppAssemblies, FindUnallowedWrites));
    }

    [PrivacyArtifactFact(PrivacyArtifact.AppBuild)]
    public void Allowlist_HasNoStaleEntries()
    {
        IEnumerable<string> writers = PrivacyAuditTargets.All.SelectMany(PrivacyIlScanner.ScanCalls).Where(PrivacyWriteSinks.IsSink).Select(call => call.CallerType);

        PrivacyAssert.NoFindings(PrivacyAuditTargets.FindStaleEntries(allowedWriters.Keys, writers, AllowlistKind));
    }

    private static IEnumerable<string> FindUnallowedWrites(string assemblyPath)
    {
        return PrivacyIlScanner.ScanCalls(assemblyPath)
            .Where(call => PrivacyWriteSinks.IsSink(call) && !allowedWriters.ContainsKey(call.CallerType))
            .Select(call => SinkFinding + call.Describe())
            .Distinct(StringComparer.Ordinal);
    }
}
