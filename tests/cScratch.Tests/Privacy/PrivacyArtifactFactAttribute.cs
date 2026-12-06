using System.Globalization;

namespace cScratch.Tests.Privacy;

/// <summary>A fact that is skipped, with the reason shown, when the artifact it audits does not exist yet.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class PrivacyArtifactFactAttribute : FactAttribute
{
    private const string AppBuildMissingFormat = "Skipped: no cScratch.dll under {0}; build src\\cScratch\\cScratch.csproj in the same configuration to audit it.";

    public PrivacyArtifactFactAttribute(PrivacyArtifact artifact)
    {
        string? reason = artifact switch
        {
            PrivacyArtifact.AppBuild => PrivacyRepository.FindAppAssemblies().Count == 0 ? Format(AppBuildMissingFormat, PrivacyRepository.AppBuildFolder) : null,
            _ => throw new ArgumentOutOfRangeException(nameof(artifact), artifact, null)
        };

        if (reason is not null)
        {
            Skip = reason;
        }
    }

    private static string Format(string format, string folder)
    {
        return string.Format(CultureInfo.InvariantCulture, format, PrivacyRepository.Relative(folder));
    }
}
