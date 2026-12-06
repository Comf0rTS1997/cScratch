namespace cScratch.Services;

/// <summary>Shows the folder scripts are loaded from in File Explorer.</summary>
public interface IScriptsFolderLauncher
{
    /// <summary>Opens the custom scripts folder when one is set, otherwise the built-in scripts folder.</summary>
    Task OpenAsync();
}
