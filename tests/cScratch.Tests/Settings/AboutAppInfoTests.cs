namespace cScratch.Tests.Settings;

public sealed class AboutAppInfoTests
{
    private static readonly Lazy<Func<string, string>> trimBuildMetadata = new(SettingsAppAssembly.LoadTrimBuildMetadata);

    [SettingsAppTheory]
    [InlineData("1.0.0", "1.0.0")]
    [InlineData("1.0.0+3f9a2c1", "1.0.0")]
    [InlineData("2.1.0-beta.1+build.5", "2.1.0-beta.1")]
    [InlineData("+only", "")]
    [InlineData("", "")]
    public void TrimBuildMetadata_DropsEverythingFromThePlusSign(string version, string expected)
    {
        Assert.Equal(expected, trimBuildMetadata.Value(version));
    }

    [SettingsAppFact]
    public void TrimBuildMetadata_NullVersion_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => trimBuildMetadata.Value(null!));
    }
}
