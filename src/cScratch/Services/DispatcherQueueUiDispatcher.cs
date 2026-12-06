using Microsoft.UI.Dispatching;

namespace cScratch.Services;

public sealed class DispatcherQueueUiDispatcher : IUiDispatcher
{
    private readonly DispatcherQueue dispatcherQueue;

    public DispatcherQueueUiDispatcher(DispatcherQueue dispatcherQueue)
    {
        this.dispatcherQueue = dispatcherQueue;
    }

    public bool TryPost(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return dispatcherQueue.TryEnqueue(() => action());
    }

    public bool TryPostAfterInput(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return dispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () => action());
    }
}
