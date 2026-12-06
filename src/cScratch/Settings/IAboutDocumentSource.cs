namespace cScratch.Settings;

/// <summary>Reads the licence texts the About page shows.</summary>
public interface IAboutDocumentSource
{
    /// <summary>The licence of cScratch itself, a text file embedded in the app; throws FileNotFoundException when it is missing.</summary>
    Task<string> ReadAppLicenceAsync(CancellationToken cancellationToken);

    /// <summary>The third-party notices, a markdown document embedded in the app; throws FileNotFoundException when it is missing.</summary>
    Task<string> ReadNoticesAsync(CancellationToken cancellationToken);

    /// <summary>The licence of the bundled script library; throws FileNotFoundException when the file is missing.</summary>
    Task<string> ReadScriptLicenceAsync(CancellationToken cancellationToken);
}
