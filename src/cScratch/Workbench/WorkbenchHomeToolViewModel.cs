using CommunityToolkit.Mvvm.Input;

namespace cScratch.Workbench;

/// <summary>One tool on the workbench home page: its names, glyph and the command that runs it.</summary>
public sealed class WorkbenchHomeToolViewModel
{
    public WorkbenchHomeToolViewModel(string name, string description, string glyph, IAsyncRelayCommand command)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(glyph);
        ArgumentNullException.ThrowIfNull(command);
        Name = name;
        Description = description;
        Glyph = glyph;
        Command = command;
    }

    public string Name { get; }

    public string Description { get; }

    public string Glyph { get; }

    public IAsyncRelayCommand Command { get; }
}
