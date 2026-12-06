using Microsoft.UI.Xaml.Controls;

namespace cScratch.Tools;

public sealed partial class ByteTextPageView : UserControl
{
    public ByteTextPageView(ByteTextPageViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ByteTextPageViewModel ViewModel { get; }
}
