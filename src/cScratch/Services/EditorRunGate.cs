namespace cScratch.Services;

/// <summary>Used from the UI thread only, so a flag is enough to serialize runs.</summary>
public sealed class EditorRunGate : IEditorRunGate
{
    public event EventHandler? Changed;

    public bool IsRunning { get; private set; }

    public async Task<bool> TryRunAsync(Func<Task> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (IsRunning)
        {
            return false;
        }

        SetRunning(true);
        try
        {
            await work();
            return true;
        }
        finally
        {
            SetRunning(false);
        }
    }

    private void SetRunning(bool running)
    {
        IsRunning = running;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
