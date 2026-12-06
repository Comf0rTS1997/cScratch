using cScratch.Tools;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.ViewModels;

/// <summary>The Tools menu entries and the shortcuts that run them.</summary>
public sealed partial class MainViewModel
{
    private ToolMenuEntry CreateToolEntry(ToolDefinition tool)
    {
        // Compare stays enabled with too few selections, so its shortcut still runs and the runner says what is missing.
        IRelayCommand command = new AsyncRelayCommand(() => RunToolAsync(tool.Kind), CanStartRun);
        return new ToolMenuEntry(
            tool.Kind,
            tool.Metadata.Name ?? tool.Kind.ToString(),
            tool.Metadata.Description ?? string.Empty,
            tool.Glyph,
            ToolMenuShortcuts.For(tool.Kind),
            command);
    }

    private Task RunToolAsync(ToolKind kind)
    {
        if (!CanStartRun())
        {
            return Task.CompletedTask;
        }

        return RunAfterPickerAsync(() => Status.RunAndReportAsync(() => toolRunner.RunAsync(kind)));
    }

    private void NotifyToolCommands()
    {
        foreach (ToolMenuEntry entry in ToolEntries)
        {
            entry.Command.NotifyCanExecuteChanged();
        }
    }
}
