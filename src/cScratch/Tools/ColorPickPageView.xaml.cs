using Microsoft.UI.Xaml.Controls;

namespace cScratch.Tools;

public sealed partial class ColorPickPageView : UserControl
{
    public ColorPickPageView(ColorPickPageViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ColorPickPageViewModel ViewModel { get; }
}
