using cScratch.Core.Scripting;

namespace cScratch.Services;

/// <summary>Runs a script on the editor's selection or whole text and applies its edits.</summary>
public interface IScriptRunner
{
    Task RunAsync(Script script);
}
