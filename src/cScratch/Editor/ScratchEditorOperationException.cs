namespace cScratch.Editor;

/// <summary>A failed editor operation; the message names the operation so a log shows where a WinRT error came from.</summary>
internal sealed class ScratchEditorOperationException : InvalidOperationException
{
    public ScratchEditorOperationException(string operation, Exception inner)
        : base($"Editor {operation} failed: {inner.Message}", inner)
    {
    }
}
