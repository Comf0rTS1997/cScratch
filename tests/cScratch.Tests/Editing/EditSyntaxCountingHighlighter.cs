using cScratch.Core.Syntax;

namespace cScratch.Tests.Editing;

/// <summary>Marks every occurrence of one word as a keyword and records how often and on how much text it ran.</summary>
internal sealed class EditSyntaxCountingHighlighter : ISyntaxHighlighter
{
    private readonly string word;

    public EditSyntaxCountingHighlighter(string word)
    {
        this.word = word;
    }

    public int CallCount { get; private set; }

    public int LongestText { get; private set; }

    public IReadOnlyList<SyntaxSpan> Highlight(string text)
    {
        CallCount++;
        LongestText = Math.Max(LongestText, text.Length);
        List<SyntaxSpan> spans = [];
        for (int index = text.IndexOf(word, StringComparison.Ordinal); index >= 0; index = text.IndexOf(word, index + word.Length, StringComparison.Ordinal))
        {
            spans.Add(new SyntaxSpan(index, word.Length, SyntaxTokenType.Keyword));
        }

        return spans;
    }
}
