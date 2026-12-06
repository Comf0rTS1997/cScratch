using cScratch.Core.Settings;

namespace cScratch.Tests.Settings;

public sealed class SettingsShortcutValidatorTests
{
    private static readonly Lazy<Func<AppKeyChord, string?>> validate = new(SettingsAppAssembly.LoadValidator);

    [SettingsAppTheory]
    [InlineData("Ctrl+Space")]
    [InlineData("Ctrl+Shift+K")]
    [InlineData("Alt+K")]
    [InlineData("Ctrl+Alt+Z")]
    [InlineData("Ctrl+Shift+Space")]
    [InlineData("Alt+F2")]
    [InlineData("Ctrl+F5")]
    [InlineData("Ctrl+3")]
    [InlineData("F2")]
    [InlineData("F12")]
    [InlineData("F24")]
    public void Validate_AllowedCombination_ReturnsNull(string text)
    {
        Assert.Null(validate.Value(Parse(text)));
    }

    [SettingsAppFact]
    public void Validate_DefaultPicker_IsAllowed()
    {
        Assert.Null(validate.Value(AppKeyChord.DefaultPicker));
    }

    [SettingsAppTheory]
    [InlineData("K")]
    [InlineData("Shift+K")]
    [InlineData("F1")]
    [InlineData("Shift+Space")]
    [InlineData("Shift+F5")]
    [InlineData("F25")]
    [InlineData("Home")]
    public void Validate_NoControlOrAlt_AsksForOne(string text)
    {
        string? problem = validate.Value(Parse(text));

        Assert.NotNull(problem);
        Assert.Contains("Ctrl or Alt", problem, StringComparison.Ordinal);
    }

    [SettingsAppTheory]
    [InlineData("Ctrl+Z")]
    [InlineData("Ctrl+Y")]
    [InlineData("Ctrl+Shift+Z")]
    [InlineData("Ctrl+A")]
    [InlineData("Ctrl+Shift+A")]
    [InlineData("Ctrl+C")]
    [InlineData("Ctrl+V")]
    [InlineData("Ctrl+X")]
    [InlineData("Ctrl+D")]
    [InlineData("Ctrl+N")]
    [InlineData("Ctrl+F")]
    [InlineData("Ctrl+Comma")]
    [InlineData("Ctrl+B")]
    [InlineData("Ctrl+Shift+B")]
    [InlineData("Ctrl+Shift+R")]
    [InlineData("Ctrl+Shift+Q")]
    [InlineData("Ctrl+Shift+E")]
    [InlineData("Ctrl+Shift+Y")]
    [InlineData("Ctrl+Shift+H")]
    [InlineData("Ctrl+Shift+C")]
    [InlineData("Ctrl+0")]
    [InlineData("Ctrl+NumberPad0")]
    [InlineData("Ctrl+Plus")]
    [InlineData("Ctrl+Add")]
    [InlineData("Ctrl+Minus")]
    [InlineData("Ctrl+Subtract")]
    [InlineData("Ctrl+E")]
    [InlineData("Ctrl+J")]
    [InlineData("Ctrl+L")]
    [InlineData("Ctrl+R")]
    [InlineData("Ctrl+1")]
    [InlineData("Ctrl+2")]
    [InlineData("Ctrl+5")]
    [InlineData("Ctrl+NumberPad1")]
    [InlineData("Ctrl+NumberPad2")]
    [InlineData("Ctrl+NumberPad5")]
    [InlineData("Ctrl+Shift+L")]
    [InlineData("F3")]
    [InlineData("Shift+F3")]
    [InlineData("F7")]
    [InlineData("Tab")]
    [InlineData("Escape")]
    [InlineData("Enter")]
    [InlineData("Alt+F4")]
    [InlineData("Alt+Tab")]
    public void Validate_ReservedCombination_NamesTheCombination(string text)
    {
        AppKeyChord chord = Parse(text);

        string? problem = validate.Value(chord);

        Assert.NotNull(problem);
        Assert.Contains(chord.ToDisplayString(), problem, StringComparison.Ordinal);
        Assert.Contains("already used", problem, StringComparison.Ordinal);
    }

    [SettingsAppTheory]
    [InlineData("Ctrl+D", "adding a selection")]
    [InlineData("Ctrl+Shift+Q", "generating a code")]
    [InlineData("Ctrl+Shift+C", "comparing selections")]
    [InlineData("Ctrl+F", "opening Find")]
    [InlineData("F3", "finding the next match")]
    [InlineData("Shift+F3", "finding the previous match")]
    public void Validate_ReservedCombination_SaysWhatItIsUsedFor(string text, string use)
    {
        string? problem = validate.Value(Parse(text));

        Assert.NotNull(problem);
        Assert.Contains(use, problem, StringComparison.Ordinal);
    }

    [SettingsAppFact]
    public void Validate_ReservedKeyNameInOtherCase_IsStillReserved()
    {
        AppKeyChord chord = new(AppKeyModifiers.Control, "comma");

        Assert.NotNull(validate.Value(chord));
    }

    [SettingsAppFact]
    public void Validate_ReservedKeyWithExtraModifier_IsAllowed()
    {
        Assert.Null(validate.Value(new AppKeyChord(AppKeyModifiers.Control | AppKeyModifiers.Alt, "Z")));
    }

    [SettingsAppFact]
    public void Validate_NullChord_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => validate.Value(null!));
    }

    private static AppKeyChord Parse(string text)
    {
        Assert.True(AppKeyChord.TryParse(text, out AppKeyChord? chord), $"\"{text}\" is not a parsable shortcut.");
        return chord;
    }
}
