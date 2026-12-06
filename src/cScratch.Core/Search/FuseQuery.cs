namespace cScratch.Core.Search;

/// <summary>A query split into whitespace-separated word patterns, built once per search.</summary>
internal sealed class FuseQuery
{
    private const char PhraseSeparator = ' ';
    private const int MinPhraseWordCount = 2;

    private FuseQuery(IReadOnlyList<FusePattern> tokens, FusePattern? phrase)
    {
        Tokens = tokens;
        Phrase = phrase;
    }

    /// <summary>One pattern per distinct word in a fixed order; an item has to match every one of them.</summary>
    public IReadOnlyList<FusePattern> Tokens { get; }

    /// <summary>The words joined in query order, or null for a single word or a phrase too long for one bitap mask.</summary>
    public FusePattern? Phrase { get; }

    /// <summary>Splits on any whitespace into at most limit pieces, the last one keeping the unsplit rest.</summary>
    public static string[] SplitWords(string query, int limit)
    {
        ArgumentNullException.ThrowIfNull(query);

        // A null separator array makes Split use every whitespace character.
        return query.Split((char[]?)null, limit, StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Returns null for a query without words, which fuse-swift treats as matching nothing.</summary>
    public static FuseQuery? Create(string query)
    {
        return Create(SplitWords(query, int.MaxValue));
    }

    /// <summary>Returns null when no word is left, ignoring blank words and repeats that differ only in case.</summary>
    public static FuseQuery? Create(IReadOnlyList<string> words)
    {
        ArgumentNullException.ThrowIfNull(words);

        List<FusePattern> tokens = [];
        foreach (string word in words.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (FusePattern.Create(word) is FusePattern token)
            {
                tokens.Add(token);
            }
        }

        if (tokens.Count == 0)
        {
            return null;
        }

        FusePattern? phrase = CreatePhrase(tokens);

        // Scoring in a fixed order keeps the float sum, and so the ranking, identical for any word order.
        tokens.Sort(CompareByText);
        return new FuseQuery(tokens, phrase);
    }

    private static int CompareByText(FusePattern left, FusePattern right)
    {
        return string.CompareOrdinal(left.Text, right.Text);
    }

    private static FusePattern? CreatePhrase(IReadOnlyList<FusePattern> tokens)
    {
        if (tokens.Count < MinPhraseWordCount)
        {
            return null;
        }

        string phrase = string.Join(PhraseSeparator, tokens.Select(token => token.Text));
        return phrase.Length <= FusePattern.MaxLength ? FusePattern.Create(phrase) : null;
    }
}
