using cScratch.Core.Scripting;
using cScratch.Core.Search;

namespace cScratch.Tests.Search;

public sealed class FuseScriptSearchTests
{
    private const double NoBias = 0;
    private const double LowerBias = -0.1;
    private const double LowestBias = -0.2;
    private const double RaisedBias = 0.1;
    private const string Base64Encode = "Base64 Encode";
    private const string Base64Decode = "Base64 Decode";
    private const string FormatJson = "Format JSON";
    private const string HexToAscii = "Hex To ASCII";

    // Metadata modelled on a typical bundled script set, biases included.
    private static readonly Script[] sampleScriptMetadata =
    [
        CreateScript("Count Lines", "count,length,size,line", "Get the line count of your text", NoBias),
        CreateScript(FormatJson, "json,prettify,clean,indent", "Cleans and format JSON documents.", NoBias),
        CreateScript("Minify JSON", "html,minify,clean,indent", "Cleans and minifies JSON documents.", LowerBias),
        CreateScript("JSON to CSV", "table,convert", "Converts JSON to comma-separated tables.", LowestBias),
        CreateScript("CSV to JSON", "table,convert", "Converts comma-separated tables to JSON.", LowestBias),
        CreateScript("Sort JSON", "json,sort", "Sort JSON", NoBias),
        CreateScript("URL Encode", "url,encode,convert", "Encodes URL entities in your text.", NoBias),
        CreateScript(Base64Encode, "base64,atob,encode", "Encodes your text to Base64", NoBias),
        CreateScript(HexToAscii, "hex,ascii,convert", "Converts hexadecimal values into ASCII characters", NoBias),
        CreateScript(Base64Decode, "base64,btoa,decode", "Decodes your text from Base64", NoBias),
        CreateScript("Format SQL", "mysql,sql,prettify,clean,indent", "Cleans and format SQL queries.", LowerBias)
    ];

    private readonly FuseScriptSearch search = new();

    [Fact]
    public void Search_ListAllQuery_ReturnsEveryScriptOrdinallyByName()
    {
        Script[] scripts =
        [
            CreateScript("b", null, null, NoBias),
            CreateScript(null, null, null, NoBias),
            CreateScript("B", null, null, NoBias),
            CreateScript("a", null, null, NoBias)
        ];

        IReadOnlyList<Script> results = search.Search(scripts, FuseScriptSearch.ListAllQuery);

        Assert.Equal([null, "B", "a", "b"], results.Select(script => script.Metadata.Name));
    }

    [Fact]
    public void Search_QueryAtMaxLength_ReturnsNothing()
    {
        string name = new('a', FuseScriptSearch.MaxQueryLength);
        Script[] scripts = [CreateScript(name, null, null, NoBias)];

        Assert.Empty(search.Search(scripts, name));
    }

    [Fact]
    public void Search_QueryJustBelowMaxLength_StillMatches()
    {
        string name = new('a', FuseScriptSearch.MaxQueryLength - 1);
        Script[] scripts = [CreateScript(name, null, null, NoBias)];

        Assert.Single(search.Search(scripts, name));
    }

    [Fact]
    public void Search_EmptyQuery_ReturnsNothing()
    {
        Assert.Empty(search.Search(sampleScriptMetadata, string.Empty));
    }

    [Fact]
    public void Search_NoMatch_ReturnsNothing()
    {
        Assert.Empty(search.Search(sampleScriptMetadata, "qqqq"));
    }

    [Fact]
    public void Search_NullMetadataIsSkipped()
    {
        Script empty = CreateScript(null, null, null, NoBias);
        Script tagsOnly = CreateScript(null, "json", null, NoBias);

        IReadOnlyList<Script> results = search.Search([empty, tagsOnly], "json");

        Assert.Same(tagsOnly, Assert.Single(results));
    }

    [Fact]
    public void Search_PositiveBias_MovesScriptUp()
    {
        Script plain = CreateScript(FormatJson, null, null, NoBias);
        Script favored = CreateScript(FormatJson, null, null, RaisedBias);

        IReadOnlyList<Script> results = search.Search([plain, favored], "json");

        Assert.Equal([favored, plain], results);
    }

    [Fact]
    public void Search_NegativeBias_MovesScriptDown()
    {
        Script demoted = CreateScript(FormatJson, null, null, LowerBias);
        Script plain = CreateScript(FormatJson, null, null, NoBias);

        IReadOnlyList<Script> results = search.Search([demoted, plain], "json");

        Assert.Equal([plain, demoted], results);
    }

    [Fact]
    public void Search_Base64_RanksBothBase64ScriptsFirst()
    {
        IReadOnlyList<Script> results = search.Search(sampleScriptMetadata, "base64");

        Assert.Equal([Base64Encode, Base64Decode], results.Take(2).Select(script => script.Metadata.Name));
    }

    [Fact]
    public void Search_Base64WithTypo_StillRanksBothBase64ScriptsFirst()
    {
        IReadOnlyList<Script> results = search.Search(sampleScriptMetadata, "base46");

        Assert.Equal([Base64Encode, Base64Decode], results.Take(2).Select(script => script.Metadata.Name));
    }

    [Fact]
    public void Search_Json_FindsFormatJsonButNotUnrelatedScripts()
    {
        IReadOnlyList<string?> names = search.Search(sampleScriptMetadata, "json").Select(script => script.Metadata.Name).ToList();

        Assert.Contains(FormatJson, names);
        Assert.DoesNotContain(HexToAscii, names);
    }

    private static Script CreateScript(string? name, string? tags, string? description, double bias)
    {
        ScriptMetadata metadata = new(name, description, tags, null, null, bias);
        return new Script(metadata, string.Empty, string.Empty, true);
    }
}
