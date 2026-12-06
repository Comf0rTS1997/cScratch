namespace cScratch.Core.Syntax;

public interface ISyntaxHighlighter
{
    /// <summary>Returns sorted, non-overlapping colored spans; uncolored gaps are omitted.</summary>
    IReadOnlyList<SyntaxSpan> Highlight(string text);
}
