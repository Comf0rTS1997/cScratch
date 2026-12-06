using Microsoft.UI.Xaml.Controls;

namespace cScratch.Workbench;

public sealed partial class WorkbenchHomePageView : UserControl
{
    public WorkbenchHomePageView(WorkbenchHomeViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public WorkbenchHomeViewModel ViewModel { get; }
}
