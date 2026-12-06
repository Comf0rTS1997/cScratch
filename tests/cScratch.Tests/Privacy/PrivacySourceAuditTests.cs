namespace cScratch.Tests.Privacy;

public sealed class PrivacySourceAuditTests
{
    [Fact]
    public void CSharpSources_ContainNoWebAddresses()
    {
        IReadOnlyList<string> findings = PrivacySourceScanner.ScanCSharp(PrivacyRepository.SourceFolder);

        PrivacyAssert.NoFindings(findings);
    }

    [Fact]
    public void XamlSources_ContainNoWebAddressesOutsideNamespaces()
    {
        IReadOnlyList<string> findings = PrivacySourceScanner.ScanXaml(PrivacyRepository.SourceFolder);

        PrivacyAssert.NoFindings(findings);
    }
}
