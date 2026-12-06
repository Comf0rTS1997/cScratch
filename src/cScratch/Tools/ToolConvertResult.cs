namespace cScratch.Tools;

/// <summary>What a conversion made, plus a hint that explains why there is no result when that is not an error.</summary>
public sealed record ToolConvertResult(string Text, string Hint)
{
    public ToolConvertResult(string text)
        : this(text, string.Empty)
    {
    }
}
