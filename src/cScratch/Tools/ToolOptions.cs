using cScratch.Core.Tools;

namespace cScratch.Tools;

/// <summary>Maps catalog option lists to the display names and indexes the dialogs' combo boxes bind to.</summary>
public static class ToolOptions
{
    public static IReadOnlyList<string> Names<T>(IReadOnlyList<ToolOption<T>> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return [.. options.Select(option => option.DisplayName)];
    }

    /// <summary>Returns the value at the index, clamped so a transient -1 from a combo box still yields a value.</summary>
    public static T ValueAt<T>(IReadOnlyList<ToolOption<T>> options, int index)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options[Math.Clamp(index, 0, options.Count - 1)].Value;
    }

    public static int IndexOf<T>(IReadOnlyList<ToolOption<T>> options, T value)
    {
        ArgumentNullException.ThrowIfNull(options);
        for (int index = 0; index < options.Count; index++)
        {
            if (EqualityComparer<T>.Default.Equals(options[index].Value, value))
            {
                return index;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(value), value, "The value is not one of the options.");
    }
}
