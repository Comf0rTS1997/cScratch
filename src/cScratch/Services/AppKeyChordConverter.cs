using cScratch.Core.Settings;
using Windows.System;

namespace cScratch.Services;

/// <summary>Maps a stored shortcut to the key and modifiers a keyboard accelerator needs.</summary>
public static class AppKeyChordConverter
{
    /// <summary>Returns false when the stored key name is not a Windows virtual key.</summary>
    public static bool TryConvert(AppKeyChord chord, out VirtualKey key, out VirtualKeyModifiers modifiers)
    {
        ArgumentNullException.ThrowIfNull(chord);
        modifiers = ToModifiers(chord.Modifiers);
        return Enum.TryParse(chord.Key, true, out key) && Enum.IsDefined(key);
    }

    private static VirtualKeyModifiers ToModifiers(AppKeyModifiers modifiers)
    {
        VirtualKeyModifiers result = VirtualKeyModifiers.None;
        if (modifiers.HasFlag(AppKeyModifiers.Control))
        {
            result |= VirtualKeyModifiers.Control;
        }

        if (modifiers.HasFlag(AppKeyModifiers.Shift))
        {
            result |= VirtualKeyModifiers.Shift;
        }

        if (modifiers.HasFlag(AppKeyModifiers.Alt))
        {
            result |= VirtualKeyModifiers.Menu;
        }

        return result;
    }
}
