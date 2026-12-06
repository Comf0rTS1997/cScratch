using System.Numerics;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;

namespace cScratch.Settings;

/// <summary>The About cards: the app header with its logo, then the licenses.</summary>
public sealed partial class AboutPageView : UserControl
{
    // The 256 pixel frame of the app icon, so the logo is never upscaled from a small frame of the .ico file.
    private const string AppIconRelativePath = @"Assets\AppIconLarge.png";
    private const string IconSizeKey = "AboutIconSize";
    private const double UnscaledFactor = 1;

    // A soft shadow that falls straight down beneath the logo.
    private const float IconShadowBlurRadius = 12;
    private const float IconShadowOffsetY = 4;
    private const float IconShadowOpacity = 0.35f;
    private const double EntranceVerticalOffset = 24;

    private readonly DropShadow iconShadow;
    private readonly SpriteVisual iconShadowVisual;
    private XamlRoot? observedRoot;
    private double decodedScale;

    public AboutPageView(AboutPageViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        Compositor compositor = ElementCompositionPreview.GetElementVisual(this).Compositor;
        iconShadow = CreateIconShadow(compositor);
        iconShadowVisual = compositor.CreateSpriteVisual();
        iconShadowVisual.Shadow = iconShadow;
        ElementCompositionPreview.SetElementChildVisual(IconShadowHost, iconShadowVisual);
        AppIcon.ImageOpened += OnIconOpened;
        AppIcon.SizeChanged += OnIconSizeChanged;
        ApplyEntranceTransition();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public AboutPageViewModel ViewModel { get; }

    private static DropShadow CreateIconShadow(Compositor compositor)
    {
        DropShadow shadow = compositor.CreateDropShadow();
        shadow.BlurRadius = IconShadowBlurRadius;
        shadow.Offset = new Vector3(0, IconShadowOffsetY, 0);
        shadow.Opacity = IconShadowOpacity;
        shadow.Color = Colors.Black;
        return shadow;
    }

    private void ApplyEntranceTransition()
    {
        if (!ViewModel.AreAnimationsEnabled)
        {
            return;
        }

        CardsPanel.ChildrenTransitions = new TransitionCollection
        {
            new EntranceThemeTransition { FromVerticalOffset = EntranceVerticalOffset, IsStaggeringEnabled = true }
        };
    }

    /// <summary>Decodes the icon at exactly the pixels it is shown at on this display, which keeps it sharp.</summary>
    private void ApplyIcon()
    {
        double scale = XamlRoot?.RasterizationScale ?? UnscaledFactor;
        if (scale == decodedScale)
        {
            return;
        }

        decodedScale = scale;
        int pixels = (int)Math.Round((double)Resources[IconSizeKey] * scale);

        // A file URI, because ms-appx resolution of loose content files is unreliable in unpackaged apps.
        AppIcon.Source = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, AppIconRelativePath)))
        {
            DecodePixelType = DecodePixelType.Physical,
            DecodePixelWidth = pixels,
            DecodePixelHeight = pixels
        };
    }

    private void OnIconOpened(object sender, RoutedEventArgs e)
    {
        // The alpha mask only holds the pixels of an image that has finished decoding, and a reloaded icon needs a new one.
        CompositionBrush? previousMask = iconShadow.Mask;
        iconShadow.Mask = AppIcon.GetAlphaMask();
        previousMask?.Dispose();
    }

    private void OnIconSizeChanged(object sender, SizeChangedEventArgs e)
    {
        iconShadowVisual.Size = AppIcon.ActualSize;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // The root exists only once the page is in the window, and its scale changes when the window moves to another display.
        observedRoot = XamlRoot;
        observedRoot.Changed += OnXamlRootChanged;
        ApplyIcon();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (observedRoot is null)
        {
            return;
        }

        observedRoot.Changed -= OnXamlRootChanged;
        observedRoot = null;
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        ApplyIcon();
    }
}
