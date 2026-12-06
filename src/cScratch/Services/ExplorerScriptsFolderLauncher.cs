using cScratch.Core.Scripting;
using cScratch.Core.Settings;
using Windows.System;

namespace cScratch.Services;

public sealed class ExplorerScriptsFolderLauncher : IScriptsFolderLauncher
{
    private readonly IAppSettingsStore settingsStore;
    private readonly ScriptPaths scriptPaths;

    public ExplorerScriptsFolderLauncher(IAppSettingsStore settingsStore, ScriptPaths scriptPaths)
    {
        this.settingsStore = settingsStore;
        this.scriptPaths = scriptPaths;
    }

    public async Task OpenAsync()
    {
        string folder = settingsStore.Load().UserScriptsFolder ?? scriptPaths.BuiltInFolder;
        if (!Directory.Exists(folder))
        {
            throw new DirectoryNotFoundException($"The scripts folder {folder} doesn't exist.");
        }

        bool launched = await Launcher.LaunchFolderPathAsync(folder);
        if (!launched)
        {
            throw new InvalidOperationException($"Windows couldn't open {folder}.");
        }
    }
}
