namespace cScratch.Tests.Privacy;

internal static class PrivacyAssert
{
    private const string FindingsHeader = "Privacy audit findings:";

    /// <summary>Fails with every finding on its own line; Assert.Empty truncates long entries.</summary>
    public static void NoFindings(IReadOnlyList<string> findings)
    {
        if (findings.Count > 0)
        {
            Assert.Fail(FindingsHeader + Environment.NewLine + string.Join(Environment.NewLine, findings));
        }
    }
}
