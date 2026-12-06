using cScratch.Core.Syntax;
using Microsoft.UI.Xaml;
using Windows.UI;

namespace cScratch.Editor;

/// <summary>Resolves the cScratch syntax colours per theme from merged theme dictionaries, since drawing text needs raw colours.</summary>
internal sealed class ScratchEditorPalette
{
    private const string LightThemeKey = "Light";
    private const string DarkThemeKey = "Dark";
    private const string DefaultThemeKey = "Default";
    private const string CommentColorKey = "ScratchSyntaxCommentColor";
    private const string StringColorKey = "ScratchSyntaxStringColor";
    private const string AttributeColorKey = "ScratchSyntaxAttributeColor";
    private const string KeywordColorKey = "ScratchSyntaxKeywordColor";
    private const string NumberColorKey = "ScratchSyntaxNumberColor";
    private const string ExtraColorKey = "ScratchSyntaxExtraColor";

    private readonly ResourceDictionary resources;
    private readonly Dictionary<ElementTheme, IReadOnlyDictionary<SyntaxTokenType, Color>> cache = [];

    public ScratchEditorPalette(ResourceDictionary resources)
    {
        this.resources = resources;
    }

    /// <summary>The colour of each syntax token type in the theme.</summary>
    public IReadOnlyDictionary<SyntaxTokenType, Color> GetColors(ElementTheme theme)
    {
        if (!cache.TryGetValue(theme, out IReadOnlyDictionary<SyntaxTokenType, Color>? colors))
        {
            colors = Load(theme == ElementTheme.Light ? LightThemeKey : DarkThemeKey);
            cache[theme] = colors;
        }

        return colors;
    }

    private static string GetColorKey(SyntaxTokenType type)
    {
        return type switch
        {
            SyntaxTokenType.Comment => CommentColorKey,
            SyntaxTokenType.String => StringColorKey,
            SyntaxTokenType.Attribute => AttributeColorKey,
            SyntaxTokenType.Keyword => KeywordColorKey,
            SyntaxTokenType.Number => NumberColorKey,
            SyntaxTokenType.Extra => ExtraColorKey,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };
    }

    private static bool TryFind(ResourceDictionary dictionary, string themeKey, string colorKey, out Color color)
    {
        if (dictionary.ThemeDictionaries.TryGetValue(themeKey, out object? themed)
            && themed is ResourceDictionary themeDictionary
            && themeDictionary.TryGetValue(colorKey, out object? value)
            && value is Color found)
        {
            color = found;
            return true;
        }

        // Later merged dictionaries win in XAML lookup, so search them last to first.
        for (int index = dictionary.MergedDictionaries.Count - 1; index >= 0; index--)
        {
            if (TryFind(dictionary.MergedDictionaries[index], themeKey, colorKey, out color))
            {
                return true;
            }
        }

        color = default;
        return false;
    }

    private Dictionary<SyntaxTokenType, Color> Load(string themeKey)
    {
        return Enum.GetValues<SyntaxTokenType>().ToDictionary(type => type, type => Find(themeKey, GetColorKey(type)));
    }

    private Color Find(string themeKey, string colorKey)
    {
        if (TryFind(resources, themeKey, colorKey, out Color color) || TryFind(resources, DefaultThemeKey, colorKey, out color))
        {
            return color;
        }

        throw new InvalidOperationException($"Palette colour '{colorKey}' is missing from the '{themeKey}' theme dictionaries.");
    }
}
