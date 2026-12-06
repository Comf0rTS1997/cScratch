using System.Collections.Frozen;

namespace cScratch.Icons;

/// <summary>Maps script icon names to Segoe Fluent Icons glyphs.</summary>
public static class ScriptIconGlyphs
{
    public const string UnknownGlyph = "";

    private const string BackToWindowGlyph = "";
    private const string BankGlyph = "";
    private const string CalculatorGlyph = "";
    private const string CharactersGlyph = "";
    private const string CodeGlyph = "";
    private const string ColorGlyph = "";
    private const string CommandPromptGlyph = "";
    private const string ContactInfoGlyph = "";
    private const string CutGlyph = "";
    private const string DeveloperToolsGlyph = "";
    private const string DiagnosticGlyph = "";
    private const string DictionaryGlyph = "";
    private const string EmojiGlyph = "";
    private const string EraseToolGlyph = "";
    private const string FilterGlyph = "";
    private const string FingerprintGlyph = "";
    private const string FontGlyph = "";
    private const string FontSizeGlyph = "";
    private const string GlobeGlyph = "";
    private const string LinkGlyph = "";
    private const string LockGlyph = "";
    private const string MessageGlyph = "";
    private const string RecentGlyph = "";
    private const string RemoveGlyph = "";
    private const string RotateGlyph = "";
    private const string RulerGlyph = "";
    private const string ShuffleGlyph = "";
    private const string SortGlyph = "";
    private const string SwitchGlyph = "";
    private const string TimeLanguageGlyph = "";
    private const string UnderscoreSpaceGlyph = "";
    private const string ViewAllGlyph = "";
    private const string WorldGlyph = "";

    private static readonly FrozenDictionary<string, string> glyphsByIconName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["abacus"] = CalculatorGlyph,
        ["broom"] = EraseToolGlyph,
        ["camel"] = FontSizeGlyph,
        ["collapse"] = BackToWindowGlyph,
        ["color-wheel"] = ColorGlyph,
        ["colosseum"] = BankGlyph,
        ["command"] = CommandPromptGlyph,
        ["counter"] = RulerGlyph,
        ["dice"] = ShuffleGlyph,
        ["elephant"] = DeveloperToolsGlyph,
        ["filtration"] = FilterGlyph,
        ["fingerprint"] = FingerprintGlyph,
        ["flask"] = DiagnosticGlyph,
        ["flip"] = RotateGlyph,
        ["globe"] = WorldGlyph,
        ["html"] = CodeGlyph,
        ["identification"] = ContactInfoGlyph,
        ["kebab"] = RemoveGlyph,
        ["link"] = LinkGlyph,
        ["metamorphose"] = SwitchGlyph,
        ["percentage"] = CharactersGlyph,
        ["pineapple"] = EmojiGlyph,
        ["quote"] = MessageGlyph,
        ["roman"] = LockGlyph,
        ["scissors"] = CutGlyph,
        ["snake"] = UnderscoreSpaceGlyph,
        ["sort-characters"] = SortGlyph,
        ["sort-numbers"] = SortGlyph,
        ["table"] = ViewAllGlyph,
        ["term"] = DictionaryGlyph,
        ["translation"] = TimeLanguageGlyph,
        ["type"] = FontGlyph,
        ["watch"] = RecentGlyph,
        ["website"] = GlobeGlyph
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public static string ForIcon(string? iconName)
    {
        if (iconName is null)
        {
            return UnknownGlyph;
        }

        return glyphsByIconName.TryGetValue(iconName, out string? glyph) ? glyph : UnknownGlyph;
    }
}
