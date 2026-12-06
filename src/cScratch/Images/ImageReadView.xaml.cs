using Microsoft.UI.Xaml.Controls;

namespace cScratch.Images;

/// <summary>The cards for the images being read; every behaviour lives in the view models.</summary>
public sealed partial class ImageReadView : UserControl
{
    public ImageReadView(ImageReadViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public ImageReadViewModel ViewModel { get; }
}
