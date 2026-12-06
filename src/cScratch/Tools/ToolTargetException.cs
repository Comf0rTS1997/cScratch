namespace cScratch.Tools;

/// <summary>The editor cannot give a tool a target right now, or its text changed under a result; the message is fit for the user.</summary>
public sealed class ToolTargetException : Exception
{
    public ToolTargetException(string message)
        : base(message)
    {
    }
}
