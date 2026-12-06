using cScratch.Tools;
using cScratch.ViewModels;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Workbench;

/// <summary>The tools on the home page; running one does what picking it in the picker does.</summary>
public sealed class WorkbenchHomeViewModel
{
    private readonly Func<IToolRunner> createRunner;
    private readonly StatusBarViewModel status;

    // The runner opens workbench pages, so it is resolved when a tool is clicked, not when the workbench is built.
    public WorkbenchHomeViewModel(ToolCatalog catalog, Func<IToolRunner> createRunner, StatusBarViewModel status)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        this.createRunner = createRunner;
        this.status = status;
        Tools = [.. catalog.Tools.Select(CreateTool)];
    }

    public IReadOnlyList<WorkbenchHomeToolViewModel> Tools { get; }

    private WorkbenchHomeToolViewModel CreateTool(ToolDefinition tool)
    {
        ToolKind kind = tool.Kind;
        AsyncRelayCommand command = new(() => RunAsync(kind));
        return new WorkbenchHomeToolViewModel(tool.Metadata.Name ?? kind.ToString(), tool.Metadata.Description ?? string.Empty, tool.Glyph, command);
    }

    private Task RunAsync(ToolKind kind)
    {
        return status.RunAndReportAsync(() => createRunner().RunAsync(kind));
    }
}
