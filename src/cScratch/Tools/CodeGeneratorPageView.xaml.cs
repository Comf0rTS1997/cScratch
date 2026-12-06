using Microsoft.UI.Xaml.Controls;

namespace cScratch.Tools;

public sealed partial class CodeGeneratorPageView : UserControl
{
    public CodeGeneratorPageView(CodeGeneratorPageViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public CodeGeneratorPageViewModel ViewModel { get; }
}
