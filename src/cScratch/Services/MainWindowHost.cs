using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace cScratch.Services;

/// <summary>Holds the main window so services can be constructed before it exists.</summary>
public sealed class MainWindowHost : IWindowHost
{
    private const double StandardDpi = 96;

    private Window? window;

    public Window Window => window ?? throw new InvalidOperationException("The main window has not been attached yet.");

    public nint Handle => WindowNative.GetWindowHandle(Window);

    public XamlRoot XamlRoot => RootElement.XamlRoot ?? throw new InvalidOperationException("The main window content is not loaded yet.");

    public FrameworkElement RootElement => Window.Content as FrameworkElement ?? throw new InvalidOperationException("The main window has no root element.");

    public double DisplayScale
    {
        get
        {
            uint dpi = NativeMethods.GetDpiForWindow(Handle);
            if (dpi == 0)
            {
                throw new InvalidOperationException("Could not read the DPI of the main window.");
            }

            return dpi / StandardDpi;
        }
    }

    public void Attach(Window mainWindow)
    {
        ArgumentNullException.ThrowIfNull(mainWindow);
        if (window is not null)
        {
            throw new InvalidOperationException("The main window is already attached.");
        }

        window = mainWindow;
    }
}
