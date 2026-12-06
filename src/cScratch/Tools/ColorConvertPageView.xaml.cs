using Microsoft.UI.Xaml.Controls;

namespace cScratch.Tools;

public sealed partial class ColorConvertPageView : UserControl
{
    public ColorConvertPageView(ColorConvertPageViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ColorConvertPageViewModel ViewModel { get; }
}
