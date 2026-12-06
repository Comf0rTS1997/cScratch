namespace cScratch.Settings;

/// <summary>What one key press means while the shortcut box records.</summary>
public enum SettingsShortcutKeyKind
{
    /// <summary>A modifier key alone, so the recorder keeps waiting for the main key.</summary>
    ModifierOnly,

    /// <summary>Escape: stop recording and keep the current shortcut.</summary>
    Cancel,

    /// <summary>Tab: move focus instead of recording.</summary>
    Navigation,

    /// <summary>A complete combination.</summary>
    Chord,

    /// <summary>A key that cannot be part of a shortcut; the reading carries the reason.</summary>
    Unsupported
}
