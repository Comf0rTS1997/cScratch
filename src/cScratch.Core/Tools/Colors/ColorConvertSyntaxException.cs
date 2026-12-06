namespace cScratch.Core.Tools.Colors;

/// <summary>Unwinds the parser from deep inside a function; the parser turns it into the error message it reports.</summary>
internal sealed class ColorConvertSyntaxException : Exception
{
    public ColorConvertSyntaxException(string message)
        : base(message)
    {
    }
}
