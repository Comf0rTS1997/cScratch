namespace cScratch.Tests.Privacy;

public sealed class PrivacySourceScannerTests
{
    [Fact]
    public void IsFlaggedCSharpLine_SvgNamespaceLiteral_IsAllowed()
    {
        const string line = "svg.Append(\"<svg xmlns=\\\"http://www.w3.org/2000/svg\\\" version=\\\"1.1\\\">\");";

        Assert.False(PrivacySourceScanner.IsFlaggedCSharpLine(line));
    }

    [Theory]
    [InlineData("var url = \"http://example.com/\";")]
    [InlineData("var url = \"https://example.com/\";")]
    [InlineData("var url = \"https://www.w3.org/2000/svg\";")]
    [InlineData("var url = \"http://www.w3.org/1999/xhtml\";")]
    [InlineData("var url = \"http://www.w3.org/2000/svg/extra\";")]
    [InlineData("var url = \"http://www.w3.org/2000/svgs\";")]
    [InlineData("var urls = \"http://www.w3.org/2000/svg http://example.com/\";")]
    public void IsFlaggedCSharpLine_AnyOtherWebAddress_IsStillFlagged(string line)
    {
        Assert.True(PrivacySourceScanner.IsFlaggedCSharpLine(line));
    }

    [Fact]
    public void IsFlaggedCSharpLine_AttributionComment_IsStillAllowed()
    {
        Assert.False(PrivacySourceScanner.IsFlaggedCSharpLine("// Ported from https://github.com/example/project"));
    }
}
