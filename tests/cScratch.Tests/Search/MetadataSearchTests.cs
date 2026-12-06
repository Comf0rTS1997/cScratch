using cScratch.Core.Scripting;
using cScratch.Core.Search;

namespace cScratch.Tests.Search;

/// <summary>The generic IMetadataSearch path, exercised with picker entries that are not scripts.</summary>
public sealed class MetadataSearchTests
{
    private const double NoBias = 0;
    private const double LowerBias = -0.1;
    private const double LowestBias = -0.2;
    private const double RaisedBias = 0.1;
    private const string CompareTool = "Compare Texts";
    private const string Base64Encode = "Base64 Encode";
    private const string Base64Decode = "Base64 Decode";
    private const string FormatJson = "Format JSON";

    private static readonly PickerEntry[] entries =
    [
        CreateEntry("Count Lines", "count,length,size,line", "Get the line count of your text", NoBias),
        CreateEntry(FormatJson, "json,prettify,clean,indent", "Cleans and format JSON documents.", NoBias),
        CreateEntry("Minify JSON", "html,minify,clean,indent", "Cleans and minifies JSON documents.", LowerBias),
        CreateEntry("JSON to CSV", "table,convert", "Converts JSON to comma-separated tables.", LowestBias),
        CreateEntry(CompareTool, "diff,compare,changes", "Shows the differences between selections.", NoBias),
        CreateEntry(Base64Encode, "base64,atob,encode", "Encodes your text to Base64", NoBias),
        CreateEntry(Base64Decode, "base64,btoa,decode", "Decodes your text from Base64", NoBias),
        CreateEntry("Hex To ASCII", "hex,ascii,convert", "Converts hexadecimal values into ASCII characters", NoBias)
    ];

    private readonly FuseScriptSearch search = new();

    private IMetadataSearch MetadataSearch => search;

    [Theory]
    [InlineData("base64")]
    [InlineData("base46")]
    [InlineData("json")]
    [InlineData("convert")]
    [InlineData("diff")]
    [InlineData("*")]
    [InlineData("")]
    public void Search_RanksEntriesExactlyLikeScriptsWithTheSameMetadata(string query)
    {
        Script[] scripts = entries.Select(entry => new Script(entry.Metadata, string.Empty, string.Empty, true)).ToArray();

        IEnumerable<string?> scriptNames = search.Search(scripts, query).Select(script => script.Metadata.Name);
        IEnumerable<string?> entryNames = Search(entries, query).Select(entry => entry.Metadata.Name);

        Assert.Equal(scriptNames, entryNames);
    }

    [Fact]
    public void Search_NativeToolTag_RanksTheToolFirst()
    {
        IReadOnlyList<PickerEntry> results = Search(entries, "diff");

        Assert.Equal(CompareTool, results[0].Metadata.Name);
    }

    [Fact]
    public void Search_ListAllQuery_ReturnsEveryEntryOrdinallyByName()
    {
        PickerEntry[] unordered =
        [
            CreateEntry("b", null, null, NoBias),
            CreateEntry(null, null, null, NoBias),
            CreateEntry("B", null, null, NoBias),
            CreateEntry("a", null, null, NoBias)
        ];

        IReadOnlyList<PickerEntry> results = Search(unordered, FuseScriptSearch.ListAllQuery);

        Assert.Equal([null, "B", "a", "b"], results.Select(entry => entry.Metadata.Name));
    }

    [Fact]
    public void Search_QueryAtMaxLength_ReturnsNothing()
    {
        string name = new('a', FuseScriptSearch.MaxQueryLength);

        Assert.Empty(Search([CreateEntry(name, null, null, NoBias)], name));
    }

    [Fact]
    public void Search_EmptyQuery_ReturnsNothingWithoutReadingMetadata()
    {
        int calls = 0;
        ScriptMetadata CountedMetadata(PickerEntry entry)
        {
            calls++;
            return entry.Metadata;
        }

        IReadOnlyList<PickerEntry> results = MetadataSearch.Search(entries, CountedMetadata, string.Empty);

        Assert.Empty(results);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Search_PositiveBias_MovesEntryUp()
    {
        PickerEntry plain = CreateEntry(FormatJson, null, null, NoBias);
        PickerEntry favored = CreateEntry(FormatJson, null, null, RaisedBias);

        Assert.Equal([favored, plain], Search([plain, favored], "json"));
    }

    [Fact]
    public void Search_ReadsMetadataOncePerEntry()
    {
        int calls = 0;
        ScriptMetadata CountedMetadata(PickerEntry entry)
        {
            calls++;
            return entry.Metadata;
        }

        MetadataSearch.Search(entries, CountedMetadata, "json");

        Assert.Equal(entries.Length, calls);
    }

    [Fact]
    public void Search_SelectorReturningNull_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => MetadataSearch.Search(entries, _ => null!, "json"));
    }

    [Fact]
    public void Search_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => MetadataSearch.Search<PickerEntry>(null!, entry => entry.Metadata, "json"));
        Assert.Throws<ArgumentNullException>(() => MetadataSearch.Search(entries, null!, "json"));
        Assert.Throws<ArgumentNullException>(() => MetadataSearch.Search(entries, entry => entry.Metadata, null!));
    }

    private IReadOnlyList<PickerEntry> Search(IReadOnlyList<PickerEntry> items, string query)
    {
        return MetadataSearch.Search(items, entry => entry.Metadata, query);
    }

    private static PickerEntry CreateEntry(string? name, string? tags, string? description, double bias)
    {
        return new PickerEntry(new ScriptMetadata(name, description, tags, null, null, bias));
    }

    /// <summary>Stand-in for a picker row that may wrap a native tool rather than a script.</summary>
    private sealed record PickerEntry(ScriptMetadata Metadata);
}
