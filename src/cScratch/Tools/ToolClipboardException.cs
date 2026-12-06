namespace cScratch.Tools;

/// <summary>The clipboard refused a copy, usually because another app held it open; the message is fit for the user.</summary>
public sealed class ToolClipboardException : Exception
{
    public ToolClipboardException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
