namespace cScratch.Core.Scripting;

/// <summary>A script failure already translated into the text shown to the user.</summary>
internal sealed class ScriptRunException : Exception
{
    public ScriptRunException(string message)
        : base(message)
    {
    }

    public ScriptRunException(string message, Exception innerException)
        : this(message, innerException, false)
    {
    }

    public ScriptRunException(string message, Exception innerException, bool isFatal)
        : base(message, innerException)
    {
        IsFatal = isFatal;
    }

    /// <summary>True when the shared script runtime is unusable and every engine on it must be recreated.</summary>
    public bool IsFatal { get; }
}
