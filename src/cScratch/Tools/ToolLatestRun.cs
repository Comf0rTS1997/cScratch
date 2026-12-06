namespace cScratch.Tools;

/// <summary>Keeps only the newest background run alive by cancelling the one before it.</summary>
public sealed class ToolLatestRun
{
    private CancellationTokenSource? current;

    /// <summary>Cancels the previous run and returns the token for the new one.</summary>
    public CancellationToken Restart()
    {
        current?.Cancel();
        current = new CancellationTokenSource();
        return current.Token;
    }

    public void Cancel()
    {
        current?.Cancel();
    }
}
