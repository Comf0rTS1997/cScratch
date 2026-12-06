namespace cScratch.Shell;

/// <summary>In-memory state of the full-window page layer; the host in the main window reacts to StateChanged.</summary>
public sealed class FullWindowPageService : IFullWindowPageService
{
    public bool IsOpen => CurrentPage is not null;

    public IFullWindowPage? CurrentPage { get; private set; }

    public event EventHandler? StateChanged;

    public void Show(IFullWindowPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        IFullWindowPage? previous = CurrentPage;
        CurrentPage = page;
        StateChanged?.Invoke(this, EventArgs.Empty);

        if (previous is not null && !ReferenceEquals(previous, page))
        {
            previous.OnClosed();
        }

        // After StateChanged, so the host has made the page visible by now.
        page.OnShown();
    }

    public void Close()
    {
        if (CurrentPage is not { } page)
        {
            return;
        }

        CurrentPage = null;
        StateChanged?.Invoke(this, EventArgs.Empty);
        page.OnClosed();
    }
}
