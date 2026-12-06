namespace cScratch.Services;

/// <summary>Lets only one script or tool run work on the editor at a time.</summary>
public interface IEditorRunGate
{
    /// <summary>Raised on the UI thread when a run starts or ends.</summary>
    event EventHandler? Changed;

    bool IsRunning { get; }

    /// <summary>Runs the work unless another run is in progress, and returns false when it was refused.</summary>
    Task<bool> TryRunAsync(Func<Task> work);
}
