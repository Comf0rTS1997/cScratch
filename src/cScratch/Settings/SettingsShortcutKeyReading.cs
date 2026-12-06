using cScratch.Core.Settings;

namespace cScratch.Settings;

/// <summary>The meaning of one key press: the combination for Chord, the reason for Unsupported.</summary>
public sealed record SettingsShortcutKeyReading(SettingsShortcutKeyKind Kind, AppKeyChord? Chord, string? Problem)
{
    public static SettingsShortcutKeyReading ModifierOnly { get; } = new(SettingsShortcutKeyKind.ModifierOnly, null, null);

    public static SettingsShortcutKeyReading Cancel { get; } = new(SettingsShortcutKeyKind.Cancel, null, null);

    public static SettingsShortcutKeyReading Navigation { get; } = new(SettingsShortcutKeyKind.Navigation, null, null);

    public static SettingsShortcutKeyReading ForChord(AppKeyChord chord)
    {
        ArgumentNullException.ThrowIfNull(chord);
        return new SettingsShortcutKeyReading(SettingsShortcutKeyKind.Chord, chord, null);
    }

    public static SettingsShortcutKeyReading Unsupported(string problem)
    {
        ArgumentNullException.ThrowIfNull(problem);
        return new SettingsShortcutKeyReading(SettingsShortcutKeyKind.Unsupported, null, problem);
    }
}
