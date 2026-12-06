using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace cScratch.Tools;

/// <summary>The swatch and format rows of a converted color; a host page sets its view model.</summary>
public sealed partial class ColorConvertOutputView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ColorConvertOutputViewModel),
        typeof(ColorConvertOutputView),
        new PropertyMetadata(null, OnViewModelChanged));

    public ColorConvertOutputView()
    {
        InitializeComponent();
    }

    public ColorConvertOutputViewModel? ViewModel
    {
        get => (ColorConvertOutputViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private static void OnViewModelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        // x:Bind does not observe the view's own dependency property, so a new view model needs an explicit refresh.
        ((ColorConvertOutputView)sender).Bindings.Update();
    }
}
