using cScratch.Core.Tools.Colors;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;

namespace cScratch.Tools;

/// <summary>The swatch and the format rows of a converted color, for any page that shows one; the host supplies Copy and an optional extra action.</summary>
public sealed partial class ColorConvertOutputViewModel : ObservableObject
{
    private readonly Action<string> copy;
    private readonly ColorConvertOutputAction? action;

    public ColorConvertOutputViewModel(Action<string> copy)
        : this(copy, null)
    {
    }

    public ColorConvertOutputViewModel(Action<string> copy, ColorConvertOutputAction? action)
    {
        ArgumentNullException.ThrowIfNull(copy);
        this.copy = copy;
        this.action = action;
        SwatchBrush = new SolidColorBrush();
        Rows = [];
    }

    /// <summary>The one brush the swatch paints with; showing a color only changes its color.</summary>
    public SolidColorBrush SwatchBrush { get; }

    [ObservableProperty]
    public partial IReadOnlyList<ColorConvertRowViewModel> Rows { get; private set; }

    [ObservableProperty]
    public partial bool HasResult { get; private set; }

    /// <summary>True when the sRGB-only formats had to gamut-map the color.</summary>
    [ObservableProperty]
    public partial bool IsGamutMapped { get; private set; }

    /// <summary>Shows the color on the UI thread, replacing whatever was shown before.</summary>
    public void Show(ColorConvertResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        ColorConvertSwatch swatch = result.Swatch;
        SwatchBrush.Color = Windows.UI.Color.FromArgb(swatch.Alpha, swatch.Red, swatch.Green, swatch.Blue);
        Rows = result.Entries.Select(entry => new ColorConvertRowViewModel(entry, copy, action)).ToList();
        IsGamutMapped = result.WasGamutMapped;
        HasResult = true;
    }

    public void Clear()
    {
        HasResult = false;
        IsGamutMapped = false;
        Rows = [];
    }
}
