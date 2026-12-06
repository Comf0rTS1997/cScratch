namespace cScratch.Core.Scripting;

public interface IScriptManager
{
    /// <summary>May be raised on any thread.</summary>
    event EventHandler<ScriptMessage>? MessagePosted;

    IReadOnlyList<Script> Scripts { get; }

    Script? LastScript { get; }

    Task LoadAsync();

    Task ReloadAsync();

    IReadOnlyList<Script> Search(string query);

    Task<ScriptRunResult> RunAsync(Script script, ScriptInput input);
}
