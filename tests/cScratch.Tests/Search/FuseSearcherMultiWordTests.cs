using cScratch.Core.Search;

namespace cScratch.Tests.Search;

public sealed class FuseSearcherMultiWordTests
{
    private const double Threshold = 0.2;
    private const int Location = 0;
    private const int Distance = 100;
    private const int Precision = 12;
    private const double MainWeight = 0.9;
    private const double SecondaryWeight = 0.6;
    private const double LowWeight = 0.2;

    private readonly FuseSearcher searcher = new(Threshold, Location, Distance);

    [Fact]
    public void Search_ItemMissingOneWord_IsExcluded()
    {
        FuseProperty[][] items =
        [
            [new FuseProperty("abc def", SecondaryWeight)],
            [new FuseProperty("abc", SecondaryWeight)]
        ];

        IReadOnlyList<FuseResult> results = searcher.Search("abc def", items, item => item);

        Assert.Equal(0, Assert.Single(results).Index);
    }

    [Fact]
    public void Search_WordsMatchingDifferentProperties_StillMatch()
    {
        FuseProperty[][] items =
        [
            [
                new FuseProperty("alpha", MainWeight),
                new FuseProperty("beta,gamma", SecondaryWeight),
                new FuseProperty("unrelated", LowWeight)
            ]
        ];

        IReadOnlyList<FuseResult> results = searcher.Search("gamma alpha", items, item => item);

        Assert.Equal(0, Assert.Single(results).Index);
    }

    [Fact]
    public void Search_Score_AveragesTheWordScores()
    {
        FuseProperty[][] items = [[new FuseProperty("abc def", SecondaryWeight)]];

        IReadOnlyList<FuseResult> results = searcher.Search("abc def", items, item => item);

        // "abc" sits at the start for 0 and "def" four characters in for 0.04, both times 1 - 0.6, averaged over two words.
        double expected = (0 + (0.04 * (1 - SecondaryWeight))) / 2;
        Assert.Equal(expected, Assert.Single(results).Score, Precision);
    }

    [Fact]
    public void Search_WordOrder_DoesNotChangeTheScore()
    {
        FuseProperty[][] items = [[new FuseProperty("abc def", SecondaryWeight), new FuseProperty("def abc xyz", LowWeight)]];

        double forward = Assert.Single(searcher.Search("abc def xyz", items, item => item)).Score;
        double backward = Assert.Single(searcher.Search("xyz def abc", items, item => item)).Score;

        Assert.Equal(forward, backward);
    }

    [Fact]
    public void Search_PhraseInTheMainPropertyInQueryOrder_RanksAboveBetterScoringScatteredMatches()
    {
        FuseProperty[][] items =
        [
            [new FuseProperty("def abc", MainWeight)],
            [new FuseProperty("x abc def", MainWeight)]
        ];

        IReadOnlyList<FuseResult> results = searcher.Search("abc def", items, item => item);

        Assert.Equal([1, 0], results.Select(result => result.Index));
        Assert.True(results[0].IsPhraseMatch);
        Assert.False(results[1].IsPhraseMatch);
        Assert.True(results[0].Score > results[1].Score);
    }

    [Fact]
    public void Search_PhraseOnlyInALowerWeightedProperty_IsNotAPhraseMatch()
    {
        FuseProperty[][] items = [[new FuseProperty("zzz", MainWeight), new FuseProperty("abc def", LowWeight)]];

        IReadOnlyList<FuseResult> results = searcher.Search("abc def", items, item => item);

        Assert.False(Assert.Single(results).IsPhraseMatch);
    }

    [Fact]
    public void Search_MainPropertyWithoutValue_IsNotAPhraseMatch()
    {
        FuseProperty[][] items = [[new FuseProperty(null, MainWeight), new FuseProperty("abc def", SecondaryWeight)]];

        IReadOnlyList<FuseResult> results = searcher.Search("abc def", items, item => item);

        Assert.False(Assert.Single(results).IsPhraseMatch);
    }

    [Fact]
    public void Search_SingleWord_NeverIsAPhraseMatch()
    {
        FuseProperty[][] items = [[new FuseProperty("abc", MainWeight)]];

        IReadOnlyList<FuseResult> results = searcher.Search("abc", items, item => item);

        Assert.False(Assert.Single(results).IsPhraseMatch);
    }

    [Fact]
    public void Search_QueryOfOnlyWhitespace_ReturnsNothing()
    {
        FuseProperty[][] items = [[new FuseProperty("abc def", SecondaryWeight)]];

        Assert.Empty(searcher.Search("   ", items, item => item));
    }

    [Fact]
    public void Search_WordsOfDifferentCase_MatchLikeLowerCaseOnes()
    {
        FuseProperty[][] items = [[new FuseProperty("Format JSON", MainWeight)]];

        double mixed = Assert.Single(searcher.Search("FORMAT  Json", items, item => item)).Score;
        double lower = Assert.Single(searcher.Search("format json", items, item => item)).Score;

        Assert.Equal(lower, mixed);
    }
}
