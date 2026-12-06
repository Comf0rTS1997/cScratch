using System.Diagnostics;
using System.Text;
using cScratch.Core.Editing;
using cScratch.Core.Scripting;

namespace cScratch.Tests.Editing;

public sealed class TextFindTests
{
    private static readonly TextFindOptions plain = new(false, false, false);
    private static readonly TextFindOptions matchCase = new(true, false, false);
    private static readonly TextFindOptions wholeWord = new(false, true, false);
    private static readonly TextFindOptions regex = new(false, false, true);

    private readonly TextFinder finder = new();

    [Fact]
    public void FindAll_EmptyQuery_FindsNothing()
    {
        TextFindResult result = Find("some text", string.Empty, plain);

        Assert.Empty(result.Matches);
        Assert.False(result.IsTruncated);
        Assert.Null(result.Error);
    }

    [Fact]
    public void FindAll_Ordinal_ReturnsEveryNonOverlappingMatchInOrder()
    {
        TextFindResult result = Find("aaaa ab aa", "aa", plain);

        Assert.Equal([new ScriptTextSpan(0, 2), new ScriptTextSpan(2, 2), new ScriptTextSpan(8, 2)], result.Matches);
    }

    [Fact]
    public void FindAll_IgnoresCaseUnlessAskedNotTo()
    {
        Assert.Equal(3, Find("Cat cAt CAT", "cat", plain).Matches.Count);
        Assert.Single(Find("Cat cAt CAT", "cAt", matchCase).Matches);
    }

    [Fact]
    public void FindAll_IgnoreCase_IsOrdinalSoTheDottedCapitalIDoesNotMatch()
    {
        string text = "I " + char.ConvertFromUtf32(0x130) + " i";

        TextFindResult result = Find(text, "i", plain);

        Assert.Equal([new ScriptTextSpan(0, 1), new ScriptTextSpan(4, 1)], result.Matches);
    }

    [Fact]
    public void FindAll_WholeWord_SkipsMatchesInsideWords()
    {
        TextFindResult result = Find("cat concat cat_x cat. (cat) cats", "cat", wholeWord);

        Assert.Equal([new ScriptTextSpan(0, 3), new ScriptTextSpan(17, 3), new ScriptTextSpan(23, 3)], result.Matches);
    }

    [Fact]
    public void FindAll_WholeWord_QueryEdgesThatAreNotWordCharactersNeedNoBoundary()
    {
        TextFindResult result = Find("x.y a.b.c", ".b.", wholeWord);

        Assert.Equal([new ScriptTextSpan(5, 3)], result.Matches);
    }

    [Fact]
    public void FindAll_WholeWord_MatchAtTextStartAndEnd_Counts()
    {
        TextFindResult result = Find("cat", "cat", wholeWord);

        Assert.Single(result.Matches);
    }

    [Fact]
    public void FindAll_Regex_FindsMatchesAndHonoursCase()
    {
        Assert.Equal([new ScriptTextSpan(2, 3), new ScriptTextSpan(8, 2)], Find("a 123 b 45", @"\d+", regex).Matches);
        Assert.Single(Find("Ab ab", "Ab", new TextFindOptions(true, false, true)).Matches);
        Assert.Equal(2, Find("Ab ab", "Ab", regex).Matches.Count);
    }

    [Fact]
    public void FindAll_Regex_AnchorsMatchAtEveryLine()
    {
        TextFindResult result = Find("ab\nab\nxab", "^ab", regex);

        Assert.Equal([new ScriptTextSpan(0, 2), new ScriptTextSpan(3, 2)], result.Matches);
    }

    [Fact]
    public void FindAll_Regex_ZeroLengthMatchesAreSkipped()
    {
        TextFindResult result = Find("baab", "a*", regex);

        Assert.Equal([new ScriptTextSpan(1, 2)], result.Matches);
    }

    [Fact]
    public void FindAll_Regex_WholeWordWrapsTheWholePattern()
    {
        TextFindResult result = Find("cat concat dog cats", "cat|dog", new TextFindOptions(false, true, true));

        Assert.Equal([new ScriptTextSpan(0, 3), new ScriptTextSpan(11, 3)], result.Matches);
    }

    [Fact]
    public void FindAll_InvalidRegex_ReturnsAnErrorInsteadOfThrowing()
    {
        TextFindResult result = Find("text", "(unclosed", regex);

        Assert.Empty(result.Matches);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public void FindAll_MoreMatchesThanTheCap_IsTruncatedAtTheCap()
    {
        string text = string.Concat(Enumerable.Repeat("a ", TextFinder.MaxMatches + 5));

        TextFindResult ordinal = Find(text, "a", plain);
        TextFindResult pattern = Find(text, "a", regex);

        Assert.Equal(TextFinder.MaxMatches, ordinal.Matches.Count);
        Assert.True(ordinal.IsTruncated);
        Assert.Equal(TextFinder.MaxMatches, pattern.Matches.Count);
        Assert.True(pattern.IsTruncated);
    }

    [Fact]
    public void FindAll_ExactlyTheCap_IsNotTruncated()
    {
        string text = string.Concat(Enumerable.Repeat("a ", TextFinder.MaxMatches));

        TextFindResult result = Find(text, "a", plain);

        Assert.Equal(TextFinder.MaxMatches, result.Matches.Count);
        Assert.False(result.IsTruncated);
    }

    [Fact]
    public void FindAll_CancelledToken_Throws()
    {
        using CancellationTokenSource source = new();
        source.Cancel();

        Assert.Throws<OperationCanceledException>(() => finder.FindAll("some text", "text", plain, source.Token));
        Assert.Throws<OperationCanceledException>(() => finder.FindAll("some text", "t", regex, source.Token));
    }

    [Fact]
    public void FindAll_TwentyMegabyteText_StaysFast()
    {
        const string Filler = "lorem ipsum dolor sit amet consectetur adipiscing elit\n";
        const string Marker = "needle fox dog LAZY\n";
        const int MarkerEvery = 1000;
        int lines = 20_000_000 / Filler.Length;
        StringBuilder builder = new(20_100_000);
        for (int index = 0; index < lines; index++)
        {
            builder.Append(index % MarkerEvery == 0 ? Marker : Filler);
        }

        string text = builder.ToString();
        int expected = (lines + MarkerEvery - 1) / MarkerEvery;
        Stopwatch watch = Stopwatch.StartNew();

        TextFindResult ordinal = Find(text, "lazy", plain);
        TextFindResult words = Find(text, "fox", wholeWord);
        TextFindResult pattern = Find(text, @"\bdog\b", regex);
        watch.Stop();

        Assert.Equal(expected, ordinal.Matches.Count);
        Assert.Equal(expected, words.Matches.Count);
        Assert.Equal(expected, pattern.Matches.Count);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"The searches took {watch.Elapsed}.");
    }

    private TextFindResult Find(string text, string query, TextFindOptions options)
    {
        return finder.FindAll(text, query, options, CancellationToken.None);
    }
}
