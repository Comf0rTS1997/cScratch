namespace cScratch.Editor;

/// <summary>Handle returned by SuspendEditing; the first Dispose releases it, later calls do nothing.</summary>
internal sealed class ScratchEditorEditingSuspension : IDisposable
{
    private readonly Action release;
    private int isReleased;

    public ScratchEditorEditingSuspension(Action release)
    {
        this.release = release;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref isReleased, 1) == 0)
        {
            release();
        }
    }
}
