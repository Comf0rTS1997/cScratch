using cScratch.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace cScratch.Shell;

/// <summary>Fills the Tools submenu from the tool catalog, so a new tool needs no menu markup.</summary>
public static class ShellToolMenu
{
    private const string IconStyleKey = "ScratchShellIconStyle";

    public static void Populate(MenuFlyoutSubItem menu, IReadOnlyList<ToolMenuEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(entries);
        foreach (ToolMenuEntry entry in entries)
        {
            menu.Items.Add(CreateItem(entry));
        }
    }

    private static MenuFlyoutItem CreateItem(ToolMenuEntry entry)
    {
        MenuFlyoutItem item = new()
        {
            Text = entry.Name,
            Icon = new FontIcon { Glyph = entry.Glyph, Style = (Style)Application.Current.Resources[IconStyleKey] },
            Command = entry.Command,
            KeyboardAcceleratorTextOverride = entry.ShortcutText
        };
        ToolTipService.SetToolTip(item, entry.Description);
        return item;
    }
}
