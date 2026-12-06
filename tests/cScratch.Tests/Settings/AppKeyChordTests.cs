using System.Text.Json;
using cScratch.Core.Settings;

namespace cScratch.Tests.Settings;

public sealed class AppKeyChordTests
{
    [Theory]
    [InlineData(AppKeyModifiers.Control, "Space", "Ctrl+Space")]
    [InlineData(AppKeyModifiers.Control | AppKeyModifiers.Shift, "K", "Ctrl+Shift+K")]
    [InlineData(AppKeyModifiers.Alt, "F2", "Alt+F2")]
    [InlineData(AppKeyModifiers.Control | AppKeyModifiers.Shift | AppKeyModifiers.Alt, "B", "Ctrl+Shift+Alt+B")]
    [InlineData(AppKeyModifiers.Control, "Number1", "Ctrl+1")]
    [InlineData(AppKeyModifiers.Control, "NumberPad1", "Ctrl+NumberPad1")]
    [InlineData(AppKeyModifiers.None, "F5", "F5")]
    public void ToDisplayString_FormatsModifiersInFixedOrder(AppKeyModifiers modifiers, string key, string expected)
    {
        Assert.Equal(expected, new AppKeyChord(modifiers, key).ToDisplayString());
    }

    [Fact]
    public void DefaultPicker_IsControlSpace()
    {
        Assert.Equal(new AppKeyChord(AppKeyModifiers.Control, "Space"), AppKeyChord.DefaultPicker);
        Assert.Equal("Ctrl+Space", AppKeyChord.DefaultPicker.ToDisplayString());
    }

    [Theory]
    [InlineData("Ctrl+Space", AppKeyModifiers.Control, "Space")]
    [InlineData("Ctrl+Shift+K", AppKeyModifiers.Control | AppKeyModifiers.Shift, "K")]
    [InlineData("Alt+F2", AppKeyModifiers.Alt, "F2")]
    [InlineData("Ctrl+1", AppKeyModifiers.Control, "Number1")]
    [InlineData("ctrl+shift+k", AppKeyModifiers.Control | AppKeyModifiers.Shift, "K")]
    [InlineData("Control+B", AppKeyModifiers.Control, "B")]
    [InlineData("Shift+Ctrl+K", AppKeyModifiers.Control | AppKeyModifiers.Shift, "K")]
    [InlineData(" Ctrl + Space ", AppKeyModifiers.Control, "Space")]
    [InlineData("F5", AppKeyModifiers.None, "F5")]
    [InlineData("Ctrl+NumberPad1", AppKeyModifiers.Control, "NumberPad1")]
    public void TryParse_ValidText_ReturnsChord(string text, AppKeyModifiers modifiers, string key)
    {
        bool parsed = AppKeyChord.TryParse(text, out AppKeyChord? chord);

        Assert.True(parsed);
        Assert.Equal(new AppKeyChord(modifiers, key), chord);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ctrl+")]
    [InlineData("+K")]
    [InlineData("Ctrl++K")]
    [InlineData("Ctrl")]
    [InlineData("Ctrl+Shift")]
    [InlineData("Hyper+K")]
    [InlineData("Ctrl+K+")]
    [InlineData("Ctrl+Spa ce")]
    [InlineData("Ctrl+F-2")]
    [InlineData("Ctrl+12")]
    public void TryParse_InvalidText_ReturnsFalse(string text)
    {
        bool parsed = AppKeyChord.TryParse(text, out AppKeyChord? chord);

        Assert.False(parsed);
        Assert.Null(chord);
    }

    [Theory]
    [InlineData(AppKeyModifiers.Control, "Space")]
    [InlineData(AppKeyModifiers.Control | AppKeyModifiers.Alt, "Number7")]
    [InlineData(AppKeyModifiers.Shift, "F12")]
    [InlineData(AppKeyModifiers.None, "Escape")]
    public void ToDisplayString_ThenTryParse_RoundTrips(AppKeyModifiers modifiers, string key)
    {
        AppKeyChord original = new(modifiers, key);

        bool parsed = AppKeyChord.TryParse(original.ToDisplayString(), out AppKeyChord? chord);

        Assert.True(parsed);
        Assert.Equal(original, chord);
    }

    [Fact]
    public void Serialize_WritesDisplayString()
    {
        string json = JsonSerializer.Serialize(new AppKeyChord(AppKeyModifiers.Control | AppKeyModifiers.Shift, "Number1"));

        using JsonDocument document = JsonDocument.Parse(json);
        Assert.Equal("Ctrl+Shift+1", document.RootElement.GetString());
    }

    [Fact]
    public void Deserialize_DisplayString_ReturnsChord()
    {
        AppKeyChord? chord = JsonSerializer.Deserialize<AppKeyChord>("\"Alt+F2\"");

        Assert.Equal(new AppKeyChord(AppKeyModifiers.Alt, "F2"), chord);
    }

    [Theory]
    [InlineData("\"nonsense+\"")]
    [InlineData("12")]
    [InlineData("{ \"a\": [1, 2] }")]
    public void Deserialize_Unparseable_ReturnsNull(string json)
    {
        Assert.Null(JsonSerializer.Deserialize<AppKeyChord>(json));
    }
}
