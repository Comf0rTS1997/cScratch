namespace cScratch.Services;

/// <summary>Runs work on the UI thread from any thread.</summary>
public interface IUiDispatcher
{
    /// <summary>Queues the action on the UI thread and returns false when the queue is shutting down.</summary>
    bool TryPost(Action action);

    /// <summary>Queues the action at low priority so input already queued, such as a key's character and release, is handled first.</summary>
    bool TryPostAfterInput(Action action);
}
