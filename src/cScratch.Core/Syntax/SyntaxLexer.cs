// Ported from the original Swift lexer (MIT, Copyright (c) 2019 Ivan Mathy).
namespace cScratch.Core.Syntax;

/// <summary>The original regex highlighter: a rough, language-agnostic coloring of numbers, words, strings and comments.</summary>
public sealed class SyntaxLexer : ISyntaxHighlighter
{
    private readonly IReadOnlyList<SyntaxTokenGenerator> generators;

    public SyntaxLexer()
    {
        // Order matters: later rules paint over earlier ones, exactly as the original lexer lists them.
        generators =
        [
            new SyntaxTokenGenerator(SyntaxPatterns.Number, SyntaxTokenType.Number, isGreedy: false),
            new SyntaxTokenGenerator(SyntaxPatterns.CommonAttributes, SyntaxTokenType.Attribute, isGreedy: false),
            new SyntaxTokenGenerator(SyntaxPatterns.MoreAttributes, SyntaxTokenType.Keyword, isGreedy: false),
            new SyntaxTokenGenerator(SyntaxPatterns.UtcDate, SyntaxTokenType.Number, isGreedy: false),
            new SyntaxTokenGenerator(SyntaxPatterns.Md5, SyntaxTokenType.Keyword, isGreedy: false),
            new SyntaxTokenGenerator(SyntaxPatterns.Tag, SyntaxTokenType.Attribute, isGreedy: false),
            new SyntaxTokenGenerator(SyntaxPatterns.JsonLabel, SyntaxTokenType.Extra, isGreedy: true),
            new SyntaxTokenGenerator(SyntaxPatterns.Quotes, SyntaxTokenType.String, isGreedy: true),
            new SyntaxTokenGenerator(SyntaxPatterns.TripleQuotes, SyntaxTokenType.String, isGreedy: true),
            new SyntaxTokenGenerator(SyntaxPatterns.LineComment, SyntaxTokenType.Comment, isGreedy: false),
            new SyntaxTokenGenerator(SyntaxPatterns.BlockComment, SyntaxTokenType.Comment, isGreedy: true),
            new SyntaxTokenGenerator(SyntaxPatterns.HtmlComment, SyntaxTokenType.Comment, isGreedy: true)
        ];
    }

    public IReadOnlyList<SyntaxSpan> Highlight(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        List<SyntaxToken> tokens = [];
        foreach (SyntaxTokenGenerator generator in generators)
        {
            tokens.AddRange(generator.Generate(text));
        }

        return SyntaxTokenResolver.Resolve(tokens, text.Length);
    }
}
