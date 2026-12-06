using Microsoft.UI.Xaml;

namespace cScratch.Services;

/// <summary>Gives services access to the main window once the composition root has created it.</summary>
public interface IWindowHost
{
    Window Window { get; }

    nint Handle { get; }

    XamlRoot XamlRoot { get; }

    FrameworkElement RootElement { get; }

    /// <summary>Physical pixels per device-independent pixel on the window's current monitor.</summary>
    double DisplayScale { get; }
}
