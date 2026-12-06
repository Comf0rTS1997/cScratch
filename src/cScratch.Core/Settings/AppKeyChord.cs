using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json.Serialization;

namespace cScratch.Core.Settings;

/// <summary>A keyboard shortcut: modifier keys plus one main key named like the Windows VirtualKey enum.</summary>
[JsonConverter(typeof(AppKeyChordJsonConverter))]
public sealed record AppKeyChord(AppKeyModifiers Modifiers, string Key)
{
    private const char Separator = '+';
    private const string NumberKeyPrefix = "Number";

    private static readonly (AppKeyModifiers Modifier, string Name)[] displayModifiers =
    [
        (AppKeyModifiers.Control, "Ctrl"),
        (AppKeyModifiers.Shift, "Shift"),
        (AppKeyModifiers.Alt, "Alt")
    ];

    private static readonly Dictionary<string, AppKeyModifiers> modifierAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ctrl"] = AppKeyModifiers.Control,
        ["Control"] = AppKeyModifiers.Control,
        ["Shift"] = AppKeyModifiers.Shift,
        ["Alt"] = AppKeyModifiers.Alt
    };

    public static AppKeyChord DefaultPicker { get; } = new(AppKeyModifiers.Control, "Space");

    /// <summary>Accepts the display form, such as Ctrl+Shift+K; a lone digit means the number-row key.</summary>
    public static bool TryParse(string text, [NotNullWhen(true)] out AppKeyChord? chord)
    {
        chord = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string[] parts = text.Split(Separator, StringSplitOptions.TrimEntries);
        if (!TryParseModifiers(parts, out AppKeyModifiers modifiers) || !TryNormalizeKey(parts[^1], out string? key))
        {
            return false;
        }

        chord = new AppKeyChord(modifiers, key);
        return true;
    }

    public string ToDisplayString()
    {
        StringBuilder text = new();
        foreach ((AppKeyModifiers modifier, string name) in displayModifiers)
        {
            if (Modifiers.HasFlag(modifier))
            {
                text.Append(name).Append(Separator);
            }
        }

        return text.Append(ToDisplayKey(Key)).ToString();
    }

    private static bool TryParseModifiers(string[] parts, out AppKeyModifiers modifiers)
    {
        modifiers = AppKeyModifiers.None;
        for (int index = 0; index < parts.Length - 1; index++)
        {
            if (!modifierAliases.TryGetValue(parts[index], out AppKeyModifiers modifier))
            {
                return false;
            }

            modifiers |= modifier;
        }

        return true;
    }

    private static bool TryNormalizeKey(string text, [NotNullWhen(true)] out string? key)
    {
        key = null;
        if (text.Length == 0 || modifierAliases.ContainsKey(text))
        {
            return false;
        }

        if (text.Length == 1 && char.IsAsciiDigit(text[0]))
        {
            key = NumberKeyPrefix + text;
            return true;
        }

        if (!char.IsAsciiLetter(text[0]) || !text.All(char.IsAsciiLetterOrDigit))
        {
            return false;
        }

        key = text.Length == 1 ? text.ToUpperInvariant() : text;
        return true;
    }

    private static string ToDisplayKey(string key)
    {
        int digitIndex = NumberKeyPrefix.Length;
        bool isNumberRowKey = key.Length == digitIndex + 1
            && key.StartsWith(NumberKeyPrefix, StringComparison.Ordinal)
            && char.IsAsciiDigit(key[digitIndex]);
        return isNumberRowKey ? key[digitIndex].ToString() : key;
    }
}
