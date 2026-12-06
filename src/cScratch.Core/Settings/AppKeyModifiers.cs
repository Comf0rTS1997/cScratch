namespace cScratch.Core.Settings;

/// <summary>Modifier keys held together with the main key of a shortcut.</summary>
[Flags]
public enum AppKeyModifiers
{
    None = 0,
    Control = 1,
    Shift = 2,
    Alt = 4
}
