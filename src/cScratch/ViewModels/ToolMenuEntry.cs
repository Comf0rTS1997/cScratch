using cScratch.Core.Settings;
using cScratch.Tools;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.ViewModels;

/// <summary>One Tools menu item: a catalog tool with its command and optional shortcut.</summary>
public sealed class ToolMenuEntry
{
    public ToolMenuEntry(ToolKind kind, string name, string description, string glyph, AppKeyChord? shortcut, IRelayCommand command)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(glyph);
        ArgumentNullException.ThrowIfNull(command);
        Kind = kind;
        Name = name;
        Description = description;
        Glyph = glyph;
        Shortcut = shortcut;
        Command = command;
    }

    public ToolKind Kind { get; }

    public string Name { get; }

    public string Description { get; }

    public string Glyph { get; }

    public AppKeyChord? Shortcut { get; }

    public string ShortcutText => Shortcut?.ToDisplayString() ?? string.Empty;

    public IRelayCommand Command { get; }
}
