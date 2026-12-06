namespace cScratch.Services;

public sealed class WindowAppLifetime : IAppLifetime
{
    private readonly IWindowHost windowHost;

    public WindowAppLifetime(IWindowHost windowHost)
    {
        this.windowHost = windowHost;
    }

    public void Exit()
    {
        // Closing the window, rather than calling Application.Exit, still raises Closed so the placement is saved.
        windowHost.Window.Close();
    }
}
