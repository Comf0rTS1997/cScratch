namespace cScratch.Services;

/// <summary>A restartable single-fire timer whose Elapsed event is raised on the UI thread.</summary>
public interface IOneShotTimer
{
    event EventHandler? Elapsed;

    /// <summary>Starts or restarts the countdown.</summary>
    void Start(TimeSpan interval);

    void Stop();
}
