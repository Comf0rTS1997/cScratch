namespace cScratch.Core.Editing;

/// <summary>How the editor marks a character so spaces, tabs and hidden characters can be seen.</summary>
public enum EditInvisibleKind
{
    None,
    Space,
    Tab,
    UnusualSpace,
    Invisible,
}
