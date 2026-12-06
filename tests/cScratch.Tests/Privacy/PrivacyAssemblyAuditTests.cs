using cScratch.Core.Scripting;

namespace cScratch.Tests.Privacy;

public sealed class PrivacyAssemblyAuditTests
{
    private const string LocationSeparator = ": ";
    private const string SocketsAssemblyName = "System.Net.Sockets";

    [Fact]
    public void CoreAssembly_HasNoNetworkReferences()
    {
        IReadOnlyList<string> findings = PrivacyMetadataScanner.Scan(typeof(Script).Assembly.Location);

        PrivacyAssert.NoFindings(findings);
    }

    // Each runtime identifier gets its own build folder, so every app build found is audited.
    [PrivacyArtifactFact(PrivacyArtifact.AppBuild)]
    public void AppAssembly_HasNoNetworkReferences()
    {
        List<string> findings = [];
        foreach (string path in PrivacyRepository.FindAppAssemblies())
        {
            findings.AddRange(PrivacyMetadataScanner.Scan(path).Select(finding => PrivacyRepository.Relative(path) + LocationSeparator + finding));
        }

        PrivacyAssert.NoFindings(findings);
    }

    // Guards the audits above against a scanner that silently finds nothing.
    [Fact]
    public void Scanner_NetworkingAssembly_IsFlagged()
    {
        IReadOnlyList<string> findings = PrivacyMetadataScanner.Scan(typeof(HttpClient).Assembly.Location);

        Assert.Contains(findings, finding => finding.EndsWith(PrivacyMetadataScanner.AssemblyReferenceFinding + SocketsAssemblyName, StringComparison.Ordinal));
    }
}
