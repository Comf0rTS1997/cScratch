using Microsoft.UI.Xaml.Controls;

namespace cScratch.Tools;

public sealed partial class HashPageView : UserControl
{
    public HashPageView(HashPageViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public HashPageViewModel ViewModel { get; }
}
