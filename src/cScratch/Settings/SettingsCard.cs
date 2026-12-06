using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace cScratch.Settings;

/// <summary>One row of the settings page: a glyph, a title with its description, and the control for the setting at the right.</summary>
public sealed class SettingsCard : ContentControl
{
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph),
        typeof(string),
        typeof(SettingsCard),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(SettingsCard),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(SettingsCard),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsDescriptionSelectableProperty = DependencyProperty.Register(
        nameof(IsDescriptionSelectable),
        typeof(bool),
        typeof(SettingsCard),
        new PropertyMetadata(false));

    /// <summary>Segoe Fluent Icons glyph shown at the left.</summary>
    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Lets the user select the description text, which a card inside an expander header must not do because it would swallow the click.</summary>
    public bool IsDescriptionSelectable
    {
        get => (bool)GetValue(IsDescriptionSelectableProperty);
        set => SetValue(IsDescriptionSelectableProperty, value);
    }
}
