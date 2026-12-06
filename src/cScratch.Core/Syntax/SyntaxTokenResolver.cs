// Ported from SavannaKit's token toggling and painting (https://github.com/IvanMathy/savannakit), MIT, Copyright (c) 2018 Louis D'hauwe.
namespace cScratch.Core.Syntax;

/// <summary>Turns raw tokens into colored spans: greedy tokens disable later-starting ones, then later rules paint over earlier ones.</summary>
internal static class SyntaxTokenResolver
{
    /// <summary>Tokens must be in generation order, which decides who wins where active tokens overlap.</summary>
    public static IReadOnlyList<SyntaxSpan> Resolve(IReadOnlyList<SyntaxToken> tokens, int textLength)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentOutOfRangeException.ThrowIfNegative(textLength);

        bool[] isActive = FindActiveTokens(tokens);
        SyntaxTokenType?[] painted = Paint(tokens, isActive, textLength);
        return ToSpans(painted);
    }

    private static bool[] FindActiveTokens(IReadOnlyList<SyntaxToken> tokens)
    {
        bool[] isActive = new bool[tokens.Count];
        int current = -1;

        // OrderBy is stable, so tokens sharing a start keep generation order as SavannaKit's sort does in practice.
        foreach (int index in Enumerable.Range(0, tokens.Count).OrderBy(index => tokens[index].Start))
        {
            SyntaxToken token = tokens[index];

            // Only the start decides, and a disabled token never becomes the current one.
            if (current >= 0 && tokens[current].IsGreedy && tokens[current].Contains(token.Start))
            {
                continue;
            }

            isActive[index] = true;
            current = index;
        }

        return isActive;
    }

    private static SyntaxTokenType?[] Paint(IReadOnlyList<SyntaxToken> tokens, bool[] isActive, int textLength)
    {
        SyntaxTokenType?[] painted = new SyntaxTokenType?[textLength];
        for (int i = 0; i < tokens.Count; i++)
        {
            if (!isActive[i])
            {
                continue;
            }

            SyntaxToken token = tokens[i];
            painted.AsSpan(token.Start, token.Length).Fill(token.Type);
        }

        return painted;
    }

    private static List<SyntaxSpan> ToSpans(SyntaxTokenType?[] painted)
    {
        List<SyntaxSpan> spans = [];
        int runStart = 0;
        for (int i = 1; i <= painted.Length; i++)
        {
            if (i < painted.Length && painted[i] == painted[runStart])
            {
                continue;
            }

            if (painted[runStart] is SyntaxTokenType type)
            {
                spans.Add(new SyntaxSpan(runStart, i - runStart, type));
            }

            runStart = i;
        }

        return spans;
    }
}
