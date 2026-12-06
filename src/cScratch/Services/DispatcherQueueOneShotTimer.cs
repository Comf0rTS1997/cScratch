using Microsoft.UI.Dispatching;

namespace cScratch.Services;

public sealed class DispatcherQueueOneShotTimer : IOneShotTimer
{
    private readonly DispatcherQueueTimer timer;

    public DispatcherQueueOneShotTimer(DispatcherQueue dispatcherQueue)
    {
        timer = dispatcherQueue.CreateTimer();
        timer.IsRepeating = false;
        timer.Tick += OnTick;
    }

    public event EventHandler? Elapsed;

    public void Start(TimeSpan interval)
    {
        timer.Stop();
        timer.Interval = interval;
        timer.Start();
    }

    public void Stop()
    {
        timer.Stop();
    }

    private void OnTick(DispatcherQueueTimer sender, object args)
    {
        timer.Stop();
        Elapsed?.Invoke(this, EventArgs.Empty);
    }
}
