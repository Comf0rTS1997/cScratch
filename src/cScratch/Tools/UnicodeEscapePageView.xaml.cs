using Microsoft.UI.Xaml.Controls;

namespace cScratch.Tools;

public sealed partial class UnicodeEscapePageView : UserControl
{
    public UnicodeEscapePageView(UnicodeEscapePageViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public UnicodeEscapePageViewModel ViewModel { get; }
}
