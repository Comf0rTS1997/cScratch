namespace cScratch.Tools;

/// <summary>Runs a native tool on the editor's selection or whole text and applies its result.</summary>
public interface IToolRunner
{
    Task RunAsync(ToolKind kind);
}
