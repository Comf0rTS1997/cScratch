// Ported from SavannaKit's RegexLexer (https://github.com/IvanMathy/savannakit), MIT, Copyright (c) 2018 Louis D'hauwe.
using System.Text.RegularExpressions;

namespace cScratch.Core.Syntax;

/// <summary>One lexer rule: every match of its regex becomes a token of its type and greediness.</summary>
internal sealed class SyntaxTokenGenerator
{
    private const int FirstCaptureGroup = 1;

    private readonly Regex regex;
    private readonly SyntaxTokenType type;
    private readonly bool isGreedy;

    public SyntaxTokenGenerator(Regex regex, SyntaxTokenType type, bool isGreedy)
    {
        ArgumentNullException.ThrowIfNull(regex);
        this.regex = regex;
        this.type = type;
        this.isGreedy = isGreedy;
    }

    /// <summary>Returns no tokens when the regex times out, so one runaway rule only loses its own colors.</summary>
    public IReadOnlyList<SyntaxToken> Generate(string text)
    {
        List<SyntaxToken> tokens = [];
        try
        {
            for (Match match = regex.Match(text); match.Success; match = match.NextMatch())
            {
                tokens.Add(CreateToken(match));
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return [];
        }

        return tokens;
    }

    private SyntaxToken CreateToken(Match match)
    {
        // Lookahead rules match empty, so SavannaKit colors their first capture instead.
        bool useCapture = match.Length == 0 && match.Groups.Count > FirstCaptureGroup && match.Groups[FirstCaptureGroup].Success;
        Group range = useCapture ? match.Groups[FirstCaptureGroup] : match;
        return new SyntaxToken(range.Index, range.Length, type, isGreedy);
    }
}
