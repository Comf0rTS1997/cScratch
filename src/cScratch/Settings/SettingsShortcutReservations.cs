using System.Diagnostics.CodeAnalysis;
using cScratch.Core.Settings;

namespace cScratch.Settings;

/// <summary>Key combinations that cScratch or Windows already uses, so the picker shortcut cannot take them over.</summary>
public static class SettingsShortcutReservations
{
    private static readonly (string Chord, string Use)[] entries =
    [
        ("Ctrl+Z", "undo"),
        ("Ctrl+Y", "redo"),
        ("Ctrl+Shift+Z", "redo"),
        ("Ctrl+A", "select all"),
        ("Ctrl+Shift+A", "a text editing command"),
        ("Ctrl+C", "copy"),
        ("Ctrl+V", "paste"),
        ("Ctrl+X", "cut"),
        ("Ctrl+D", "adding a selection"),
        ("Ctrl+N", "clearing the editor"),
        ("Ctrl+F", "opening Find"),
        ("Ctrl+Comma", "opening the settings"),
        ("Ctrl+B", "opening the command picker"),
        ("Ctrl+Shift+B", "running the last script again"),
        ("Ctrl+Shift+R", "reloading the scripts"),
        ("Ctrl+Shift+Q", "generating a code"),
        ("Ctrl+Shift+E", "encrypting text"),
        ("Ctrl+Shift+Y", "decrypting text"),
        ("Ctrl+Shift+H", "calculating a hash"),
        ("Ctrl+Shift+C", "comparing selections"),
        ("Ctrl+0", "resetting the zoom"),
        ("Ctrl+NumberPad0", "resetting the zoom"),
        ("Ctrl+Plus", "zooming in"),
        ("Ctrl+Add", "zooming in"),
        ("Ctrl+Minus", "zooming out"),
        ("Ctrl+Subtract", "zooming out"),
        ("Ctrl+E", "a text editing command"),
        ("Ctrl+J", "a text editing command"),
        ("Ctrl+L", "a text editing command"),
        ("Ctrl+R", "a text editing command"),
        ("Ctrl+1", "a text editing command"),
        ("Ctrl+2", "a text editing command"),
        ("Ctrl+5", "a text editing command"),
        ("Ctrl+NumberPad1", "a text editing command"),
        ("Ctrl+NumberPad2", "a text editing command"),
        ("Ctrl+NumberPad5", "a text editing command"),
        ("Ctrl+Shift+L", "a text editing command"),
        ("F3", "finding the next match"),
        ("Shift+F3", "finding the previous match"),
        ("F7", "jumping to the next change in a comparison"),
        ("Tab", "moving between controls and typing tabs"),
        ("Escape", "closing and canceling"),
        ("Enter", "confirming and starting new lines"),
        ("Alt+F4", "closing the window, in Windows"),
        ("Alt+Tab", "switching windows, in Windows"),
        ("Alt+Escape", "switching windows, in Windows"),
        ("Alt+Space", "the window menu, in Windows"),
        ("Ctrl+Escape", "the Start menu, in Windows")
    ];

    private static readonly Dictionary<AppKeyChord, string> uses = BuildUses();

    /// <summary>Finds what the combination is already used for, such as "undo".</summary>
    public static bool TryGetUse(AppKeyChord chord, [NotNullWhen(true)] out string? use)
    {
        ArgumentNullException.ThrowIfNull(chord);
        return uses.TryGetValue(chord, out use);
    }

    private static Dictionary<AppKeyChord, string> BuildUses()
    {
        Dictionary<AppKeyChord, string> table = new(new ChordComparer());
        foreach ((string text, string use) in entries)
        {
            if (!AppKeyChord.TryParse(text, out AppKeyChord? chord))
            {
                throw new InvalidOperationException($"The reserved shortcut \"{text}\" is not a valid key combination.");
            }

            table.Add(chord, use);
        }

        return table;
    }

    // Key names compare without case, because a settings file can be edited by hand.
    private sealed class ChordComparer : IEqualityComparer<AppKeyChord>
    {
        public bool Equals(AppKeyChord? x, AppKeyChord? y)
        {
            if (x is null || y is null)
            {
                return x is null && y is null;
            }

            return x.Modifiers == y.Modifiers && string.Equals(x.Key, y.Key, StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode(AppKeyChord chord)
        {
            return HashCode.Combine(chord.Modifiers, StringComparer.OrdinalIgnoreCase.GetHashCode(chord.Key));
        }
    }
}
