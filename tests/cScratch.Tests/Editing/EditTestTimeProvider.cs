namespace cScratch.Tests.Editing;

internal sealed class EditTestTimeProvider : TimeProvider
{
    private long ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp()
    {
        return ticks;
    }

    public void Advance(TimeSpan delta)
    {
        ticks += delta.Ticks;
    }
}
