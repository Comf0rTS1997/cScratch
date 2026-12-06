using System.Text;

namespace cScratch.Settings;

public sealed class AboutDocumentSource : IAboutDocumentSource
{
    private const string AppLicenceResourceName = "cScratch.About.License.txt";
    private const string NoticesResourceName = "cScratch.About.ThirdPartyNotices.md";
    private const string ScriptsFolderName = "Scripts";
    private const string ScriptLicenceFileName = "LICENSE-scripts.txt";

    private readonly string scriptLicencePath = Path.Combine(AppContext.BaseDirectory, ScriptsFolderName, ScriptLicenceFileName);

    public Task<string> ReadAppLicenceAsync(CancellationToken cancellationToken)
    {
        return ReadResourceAsync(AppLicenceResourceName, cancellationToken);
    }

    public Task<string> ReadNoticesAsync(CancellationToken cancellationToken)
    {
        return ReadResourceAsync(NoticesResourceName, cancellationToken);
    }

    public Task<string> ReadScriptLicenceAsync(CancellationToken cancellationToken)
    {
        return File.ReadAllTextAsync(scriptLicencePath, cancellationToken);
    }

    private static async Task<string> ReadResourceAsync(string resourceName, CancellationToken cancellationToken)
    {
        await using Stream stream = typeof(AboutDocumentSource).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"{resourceName} isn't embedded in the app.");
        using StreamReader reader = new(stream, Encoding.UTF8);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
