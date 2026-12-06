using cScratch.Editor;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace cScratch.Compare;

/// <summary>Small square in the editor mark colour of a selection, so each compare side matches its highlight.</summary>
public sealed partial class CompareSelectionSwatch : UserControl
{
    public static readonly DependencyProperty ColorIndexProperty = DependencyProperty.Register(
        nameof(ColorIndex),
        typeof(int),
        typeof(CompareSelectionSwatch),
        new PropertyMetadata(0, OnColorIndexChanged));

    private const string Mark0StateName = "Mark0";
    private const string Mark1StateName = "Mark1";
    private const string Mark2StateName = "Mark2";
    private const string Mark3StateName = "Mark3";
    private const string Mark4StateName = "Mark4";
    private const string Mark5StateName = "Mark5";

    // Names, not x:Name fields, because WinUI may create visual states lazily and leave those fields null.
    private static readonly string[] MarkStateNames =
    [
        Mark0StateName,
        Mark1StateName,
        Mark2StateName,
        Mark3StateName,
        Mark4StateName,
        Mark5StateName
    ];

    public CompareSelectionSwatch()
    {
        if (MarkStateNames.Length != ScratchEditorSelection.ColorCount)
        {
            throw new InvalidOperationException("The swatch needs one visual state per editor mark colour.");
        }

        InitializeComponent();
    }

    public int ColorIndex
    {
        get => (int)GetValue(ColorIndexProperty);
        set => SetValue(ColorIndexProperty, value);
    }

    private static void OnColorIndexChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((CompareSelectionSwatch)sender).UpdateVisualState();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateVisualState();
    }

    private void UpdateVisualState()
    {
        // Mark indices cycle through the palette, as in the editor.
        int count = MarkStateNames.Length;
        int index = ((ColorIndex % count) + count) % count;
        VisualStateManager.GoToState(this, MarkStateNames[index], false);
    }
}
