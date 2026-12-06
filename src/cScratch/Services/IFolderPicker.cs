namespace cScratch.Services;

/// <summary>Asks the user to choose a folder.</summary>
public interface IFolderPicker
{
    /// <summary>Returns the chosen folder path, or null when the user cancels.</summary>
    Task<string?> PickFolderAsync();
}
