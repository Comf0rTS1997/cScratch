using cScratch.Core.Search;

namespace cScratch.Tests.Search;

public sealed class FuseSearcherTests
{
    private const double Threshold = 0.2;
    private const int Location = 0;
    private const int Distance = 100;
    private const int Precision = 12;
    private const string Query = "abc";
    private const string ExactText = "abc";
    private const string ShiftedText = "xabc";
    private const string UnrelatedText = "zzz";

    // "abc" found one character in costs proximity 1 / distance 100 and no errors.
    private const double ShiftedScore = 0.01;

    private readonly FuseSearcher searcher = new(Threshold, Location, Distance);

    [Fact]
    public void Search_ExactMatchIgnoringCase_ScoresZero()
    {
        double? score = searcher.Search(FusePattern.Create("Base64"), "BASE64");

        Assert.Equal(0, score);
    }

    [Fact]
    public void Search_PrefixMatch_ScoresZero()
    {
        double? score = searcher.Search(FusePattern.Create(Query), "abcd");

        Assert.Equal(0, score);
    }

    [Fact]
    public void Search_MatchOneCharacterIn_ScoresItsProximity()
    {
        double? score = searcher.Search(FusePattern.Create(Query), ShiftedText);

        Assert.NotNull(score);
        Assert.Equal(ShiftedScore, score.Value, Precision);
    }

    [Fact]
    public void Search_OneInsertedCharacter_ScoresOneErrorOverPatternLength()
    {
        const string typo = "basee64";

        double? score = searcher.Search(FusePattern.Create(typo), "Base64 Encode");

        Assert.NotNull(score);
        Assert.Equal(1.0 / typo.Length, score.Value, Precision);
    }

    [Fact]
    public void Search_TransposedCharacters_CostTwoErrorsAndMissTheThreshold()
    {
        Assert.Null(searcher.Search(FusePattern.Create("fromat"), "Format JSON"));
    }

    [Fact]
    public void Search_NoMatch_ReturnsNull()
    {
        Assert.Null(searcher.Search(FusePattern.Create(Query), UnrelatedText));
    }

    [Fact]
    public void Search_MatchOutsideDistanceWindow_ReturnsNull()
    {
        string farText = new string('x', 48) + "ab";

        Assert.Null(searcher.Search(FusePattern.Create("ab"), farText));
    }

    [Fact]
    public void Search_EmptyPattern_ReturnsNull()
    {
        FusePattern? pattern = FusePattern.Create(string.Empty);

        Assert.Null(pattern);
        Assert.Null(searcher.Search(pattern, ExactText));
    }

    [Fact]
    public void SearchItems_WeightsAndAveragesOnlyMatchedProperties()
    {
        FuseProperty[][] items =
        [
            [
                new FuseProperty(ShiftedText, FuseScriptSearch.NameWeight),
                new FuseProperty(ExactText, FuseScriptSearch.TagsWeight),
                new FuseProperty(UnrelatedText, FuseScriptSearch.DescriptionWeight)
            ]
        ];

        IReadOnlyList<FuseResult> results = searcher.Search(Query, items, item => item);

        // 0.01 * (1 - 0.9) for the name plus 0 * (1 - 0.6) for the tags, averaged over the two matches.
        double expected = ((ShiftedScore * (1 - FuseScriptSearch.NameWeight)) + (0 * (1 - FuseScriptSearch.TagsWeight))) / 2;
        FuseResult result = Assert.Single(results);
        Assert.Equal(0.0005, result.Score, Precision);
        Assert.Equal(expected, result.Score, Precision);
    }

    [Fact]
    public void SearchItems_NullPropertiesAreSkipped()
    {
        FuseProperty[][] items =
        [
            [
                new FuseProperty(null, FuseScriptSearch.NameWeight),
                new FuseProperty(ShiftedText, FuseScriptSearch.TagsWeight),
                new FuseProperty(null, FuseScriptSearch.DescriptionWeight)
            ],
            [new FuseProperty(null, FuseScriptSearch.NameWeight), new FuseProperty(null, FuseScriptSearch.TagsWeight)]
        ];

        IReadOnlyList<FuseResult> results = searcher.Search(Query, items, item => item);

        FuseResult result = Assert.Single(results);
        Assert.Equal(0, result.Index);
        Assert.Equal(ShiftedScore * (1 - FuseScriptSearch.TagsWeight), result.Score, Precision);
    }

    [Fact]
    public void SearchItems_ExactMatchAtFullWeight_ScoresOneThousandth()
    {
        FuseProperty[][] items = [[new FuseProperty(ExactText, 1)]];

        IReadOnlyList<FuseResult> results = searcher.Search(Query, items, item => item);

        Assert.Equal(0.001, Assert.Single(results).Score, Precision);
    }

    [Fact]
    public void SearchItems_SortsByScoreKeepingListOrderForTies()
    {
        FuseProperty[][] items =
        [
            [new FuseProperty(ShiftedText, 0.6)],
            [new FuseProperty(UnrelatedText, 0.6)],
            [new FuseProperty(ExactText, 0.6)],
            [new FuseProperty(ExactText, 0.6)]
        ];

        IReadOnlyList<FuseResult> results = searcher.Search(Query, items, item => item);

        Assert.Equal([2, 3, 0], results.Select(result => result.Index));
    }

    [Fact]
    public void SearchItems_EmptyQuery_ReturnsNothing()
    {
        FuseProperty[][] items = [[new FuseProperty(ExactText, 0.6)]];

        Assert.Empty(searcher.Search(string.Empty, items, item => item));
    }
}
