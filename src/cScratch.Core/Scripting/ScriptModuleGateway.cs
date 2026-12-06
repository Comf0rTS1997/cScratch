namespace cScratch.Core.Scripting;

/// <summary>Target of the require() loader delegate, holding only what module loading needs and exposing no members to scripts.</summary>
internal sealed class ScriptModuleGateway
{
    private readonly Script script;
    private readonly ScriptModuleLoader modules;

    private ScriptModuleGateway(Script script, ScriptModuleLoader modules)
    {
        this.script = script;
        this.modules = modules;
    }

    /// <summary>Creates the loader the bridge calls for require(); it returns wrapped module source or null.</summary>
    public static Func<string, string?> CreateLoader(Script script, ScriptModuleLoader modules)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(modules);
        return new ScriptModuleGateway(script, modules).Load;
    }

    // Private so a leaked delegate's Target shows scripts nothing to call.
    private string? Load(string path)
    {
        return modules.Load(script, path);
    }
}
