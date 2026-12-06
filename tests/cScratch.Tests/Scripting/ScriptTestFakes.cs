using cScratch.Core.Scripting;
using cScratch.Core.Search;
using cScratch.Core.Settings;

namespace cScratch.Tests.Scripting;

internal sealed class ScriptTestSettingsStore : IAppSettingsStore
{
    private AppSettings settings;

    public ScriptTestSettingsStore(AppSettings settings)
    {
        this.settings = settings;
    }

    public event EventHandler<AppSettings>? Saved;

    public AppSettings Load()
    {
        return settings;
    }

    public void Save(AppSettings settings)
    {
        this.settings = settings;
        Saved?.Invoke(this, settings);
    }
}

internal sealed class ScriptTestSearch : IScriptSearch
{
    public IReadOnlyList<Script>? LastScripts { get; private set; }

    public string? LastQuery { get; private set; }

    public IReadOnlyList<Script> Search(IReadOnlyList<Script> scripts, string query)
    {
        LastScripts = scripts;
        LastQuery = query;
        return [.. scripts.Where(script => script.Metadata.Name?.Contains(query, StringComparison.OrdinalIgnoreCase) == true)];
    }
}
