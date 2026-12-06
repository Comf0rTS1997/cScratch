namespace cScratch.Core.Syntax;

/// <summary>A raw lexer match before greedy resolution, in UTF-16 offsets like NSRange.</summary>
internal readonly record struct SyntaxToken(int Start, int Length, SyntaxTokenType Type, bool IsGreedy)
{
    /// <summary>Same test as NSRange.contains: the position lies in [Start, Start + Length).</summary>
    public bool Contains(int position)
    {
        return position >= Start && position - Start < Length;
    }
}
