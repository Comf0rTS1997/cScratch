namespace cScratch.Core.Tools.Encodings;

/// <summary>Text that cannot be converted to or from bytes, with a message fit for the user.</summary>
public sealed class ToolEncodingException : FormatException
{
    public ToolEncodingException(string message)
        : base(message)
    {
    }

    public ToolEncodingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
