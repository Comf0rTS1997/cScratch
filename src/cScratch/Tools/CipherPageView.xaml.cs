using Microsoft.UI.Xaml.Controls;

namespace cScratch.Tools;

public sealed partial class CipherPageView : UserControl
{
    public CipherPageView(CipherPageViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public CipherPageViewModel ViewModel { get; }

    // x:Bind invokes page functions through the instance, so this cannot be static.
    private InfoBarSeverity ToSeverity(bool isInsecure)
    {
        return isInsecure ? InfoBarSeverity.Warning : InfoBarSeverity.Informational;
    }
}
