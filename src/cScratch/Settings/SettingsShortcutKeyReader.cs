using cScratch.Core.Settings;
using Microsoft.UI.Input;
using Windows.System;
using Windows.UI.Core;

namespace cScratch.Settings;

/// <summary>Turns a key press in the shortcut box into a combination, reading the modifiers that are held right now.</summary>
public static class SettingsShortcutKeyReader
{
    private const string UnsupportedKeyMessage = "That key can't be part of a shortcut. Try a letter, a digit or a function key.";
    private const string WindowsKeyMessage = "Shortcuts can't include the Windows key.";

    private static readonly HashSet<VirtualKey> modifierKeys =
    [
        VirtualKey.Control,
        VirtualKey.LeftControl,
        VirtualKey.RightControl,
        VirtualKey.Shift,
        VirtualKey.LeftShift,
        VirtualKey.RightShift,
        VirtualKey.Menu,
        VirtualKey.LeftMenu,
        VirtualKey.RightMenu,
        VirtualKey.LeftWindows,
        VirtualKey.RightWindows
    ];

    public static SettingsShortcutKeyReading Read(VirtualKey key)
    {
        if (modifierKeys.Contains(key))
        {
            return SettingsShortcutKeyReading.ModifierOnly;
        }

        AppKeyModifiers modifiers = ReadModifiers();
        bool holdsNoCtrlOrAlt = (modifiers & ~AppKeyModifiers.Shift) == AppKeyModifiers.None;
        if (key == VirtualKey.Escape && modifiers == AppKeyModifiers.None)
        {
            return SettingsShortcutKeyReading.Cancel;
        }

        if (key == VirtualKey.Tab && holdsNoCtrlOrAlt)
        {
            return SettingsShortcutKeyReading.Navigation;
        }

        if (IsDown(VirtualKey.LeftWindows) || IsDown(VirtualKey.RightWindows))
        {
            return SettingsShortcutKeyReading.Unsupported(WindowsKeyMessage);
        }

        // Keys without a VirtualKey name, such as the punctuation keys, would reach the settings file as a bare number.
        string? name = Enum.GetName(key);
        if (name is null || !char.IsAsciiLetter(name[0]))
        {
            return SettingsShortcutKeyReading.Unsupported(UnsupportedKeyMessage);
        }

        return SettingsShortcutKeyReading.ForChord(new AppKeyChord(modifiers, name));
    }

    private static AppKeyModifiers ReadModifiers()
    {
        AppKeyModifiers modifiers = AppKeyModifiers.None;
        if (IsDown(VirtualKey.Control))
        {
            modifiers |= AppKeyModifiers.Control;
        }

        if (IsDown(VirtualKey.Shift))
        {
            modifiers |= AppKeyModifiers.Shift;
        }

        if (IsDown(VirtualKey.Menu))
        {
            modifiers |= AppKeyModifiers.Alt;
        }

        return modifiers;
    }

    private static bool IsDown(VirtualKey key)
    {
        return InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
    }
}
