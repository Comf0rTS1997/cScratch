using System.Globalization;
using cScratch.Core.Settings;

namespace cScratch.Settings;

/// <summary>Decides whether a key combination may open the command picker.</summary>
public static class SettingsShortcutValidator
{
    private const AppKeyModifiers RequiredModifiers = AppKeyModifiers.Control | AppKeyModifiers.Alt;
    private const string FunctionKeyPrefix = "F";
    private const int FirstAllowedFunctionKey = 2;
    private const int LastAllowedFunctionKey = 24;
    private const string ReservedFormat = "{0} is already used for {1}. Pick another shortcut.";
    private const string NeedsModifierMessage = "Include Ctrl or Alt, or use a single function key from F2 to F24.";

    /// <summary>Returns why the combination cannot open the picker, or null when it can.</summary>
    public static string? Validate(AppKeyChord chord)
    {
        ArgumentNullException.ThrowIfNull(chord);
        if (SettingsShortcutReservations.TryGetUse(chord, out string? use))
        {
            return string.Format(CultureInfo.CurrentCulture, ReservedFormat, chord.ToDisplayString(), use);
        }

        bool isAllowed = (chord.Modifiers & RequiredModifiers) != AppKeyModifiers.None || IsLoneFunctionKey(chord);
        return isAllowed ? null : NeedsModifierMessage;
    }

    private static bool IsLoneFunctionKey(AppKeyChord chord)
    {
        if (chord.Modifiers != AppKeyModifiers.None || !chord.Key.StartsWith(FunctionKeyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        ReadOnlySpan<char> number = chord.Key.AsSpan(FunctionKeyPrefix.Length);
        return int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int index)
            && index >= FirstAllowedFunctionKey
            && index <= LastAllowedFunctionKey;
    }
}
