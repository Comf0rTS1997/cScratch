using System.Buffers;

namespace cScratch.Core.Settings;

/// <summary>The editor font as the user chose it: a family name and a base size in points, always within the supported range.</summary>
public sealed record AppEditorFont
{
    public const string DefaultFamily = "Cascadia Mono";
    public const double DefaultSize = 15;
    public const double MinSize = 8;
    public const double MaxSize = 48;

    // Longest family name or fallback chain the editor font accepts.
    public const int MaxFamilyLength = 31;

    private const string BackupFamily = "Consolas";
    private const char ChainSeparatorCharacter = ',';
    private const string ChainSeparator = ", ";
    private const int SizeDecimals = 1;

    private static readonly string[] fallbackFamilies = [DefaultFamily, BackupFamily];

    // A family name never holds these, and they would turn it into a font file path or address.
    private static readonly SearchValues<char> forbiddenFamilyCharacters = SearchValues.Create("/\\:#");

    private AppEditorFont(string family, double size)
    {
        Family = family;
        Size = size;
    }

    public static AppEditorFont Default { get; } = new(DefaultFamily, DefaultSize);

    public string Family { get; }

    /// <summary>Size in points before the editor zoom is applied.</summary>
    public double Size { get; }

    /// <summary>The chosen family followed by the default families that fit, so a font that is not installed still renders.</summary>
    public string FamilyChain => BuildFamilyChain(Family);

    public static AppEditorFont Create(string? family, double size)
    {
        return new AppEditorFont(NormalizeFamily(family), ClampSize(size));
    }

    /// <summary>Trims the name; a blank, over-long or unsafe name becomes the default family.</summary>
    public static string NormalizeFamily(string? family)
    {
        string trimmed = family?.Trim() ?? string.Empty;
        return IsUsableFamily(trimmed) ? trimmed : DefaultFamily;
    }

    /// <summary>Limits the size to the supported range and rounds away noise; NaN becomes the default size.</summary>
    public static double ClampSize(double size)
    {
        return double.IsNaN(size) ? DefaultSize : Math.Round(Math.Clamp(size, MinSize, MaxSize), SizeDecimals);
    }

    /// <summary>Puts the chosen family first and then each default family once, ignoring letter case, while the chain stays within the length limit.</summary>
    public static string BuildFamilyChain(string family)
    {
        ArgumentNullException.ThrowIfNull(family);
        List<string> families = [.. family.Split(ChainSeparatorCharacter, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase)];
        string chain = string.Join(ChainSeparator, families);
        foreach (string fallback in fallbackFamilies)
        {
            string extended = families.Count == 0 ? fallback : chain + ChainSeparator + fallback;
            if (families.Contains(fallback, StringComparer.OrdinalIgnoreCase) || extended.Length > MaxFamilyLength)
            {
                continue;
            }

            families.Add(fallback);
            chain = extended;
        }

        return chain;
    }

    private static bool IsUsableFamily(string family)
    {
        return family.Length > 0
            && family.Length <= MaxFamilyLength
            && !family.AsSpan().ContainsAny(forbiddenFamilyCharacters)
            && !family.Any(char.IsControl);
    }
}
