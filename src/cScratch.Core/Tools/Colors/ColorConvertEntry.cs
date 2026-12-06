namespace cScratch.Core.Tools.Colors;

/// <summary>One format of a converted color: its name, a short note on where it is used, the text to copy, and whether that text reads back as the same color.</summary>
public sealed record ColorConvertEntry(string Name, string Details, string Value, bool ReadsBackAsSameColor)
{
    public ColorConvertEntry(string name, string details, string value)
        : this(name, details, value, true)
    {
    }
}
