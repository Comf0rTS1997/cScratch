using cScratch.Core.Scripting;
using cScratch.Core.Search;
using cScratch.Tests.Scripting;

namespace cScratch.Tests.Search;

public sealed class FuseScriptSearchWordOrderTests
{
    private const double NoBias = 0;
    private const double RaisedBias = 0.1;
    private const string ScriptSearchPattern = "*.js";
    private const string ToolAuthor = "cScratch";
    private const string FormatJson = "Format JSON";
    private const string Base64Decode = "Base64 Decode";
    private const string CalculateHash = "Calculate hash";
    private const string RemoveDuplicateLines = "Remove Duplicate Lines";
    private const string TextToBinary = "Text to Binary";
    private const int LongWordLength = 200;
    private const int WordsPerFieldForNine = 3;
    private const int WordsForLongPhrase = 6;
    private const int WordsPerFieldForLongPhrase = 2;
    private const int LongPhraseWordLength = 10;

    // The built-in scripts plus the native tools, which the Core tests cannot take from the app's ToolCatalog.
    private static readonly ScriptMetadata[] pickerMetadata =
    [
        .. LoadBuiltInMetadata(),
        CreateMetadata("Generate code", "Turn text into QR codes or barcodes", "qr,qrcode,barcode,datamatrix,aztec,pdf417,ean,upc,code128,code39,itf,codabar,label", NoBias),
        CreateMetadata("Read codes & text", "Read barcodes and text in images", "read,scan,decode,qr,barcode,ocr,text,label,image", NoBias),
        CreateMetadata("Encrypt text", "Lock text with a password or key", "encrypt,cipher,aes,rsa,chacha,crypt,secure", NoBias),
        CreateMetadata("Decrypt text", "Unlock text that was encrypted", "decrypt,cipher,aes,rsa,crypt", NoBias),
        CreateMetadata(CalculateHash, "Get a hash or checksum of text", "hash,digest,checksum,md5,sha,crc,blake,hmac", NoBias),
        CreateMetadata("Compare selections", "See what differs between your selections", "compare,diff,difference,changes", NoBias)
    ];

    private readonly FuseScriptSearch search = new();

    [Theory]
    [InlineData("format json", FormatJson)]
    [InlineData("json format", FormatJson)]
    [InlineData("JSON  format", FormatJson)]
    [InlineData("  FORMAT   Json  ", FormatJson)]
    [InlineData("json\tformat", FormatJson)]
    [InlineData("json prettify", FormatJson)]
    [InlineData("prettify json", FormatJson)]
    [InlineData("base64 decode", Base64Decode)]
    [InlineData("decode base64", Base64Decode)]
    [InlineData("hash calculate", CalculateHash)]
    [InlineData("calculate hash", CalculateHash)]
    [InlineData("duplicate lines remove", RemoveDuplicateLines)]
    [InlineData("lines remove duplicate", RemoveDuplicateLines)]
    public void Search_WordsInAnyOrderSpacingAndCase_RankTheSameItemFirst(string query, string expectedName)
    {
        IReadOnlyList<ScriptMetadata> results = Search(pickerMetadata, query);

        Assert.NotEmpty(results);
        Assert.Equal(expectedName, results[0].Name);
    }

    [Theory]
    [InlineData("json csv", "csv json")]
    [InlineData("url encode", "encode url")]
    [InlineData("hash calculate", "calculate hash")]
    [InlineData("lines count", "count lines")]
    public void Search_SwappedWords_ReturnTheSameRanking(string query, string swapped)
    {
        IEnumerable<string?> expected = Search(pickerMetadata, query).Select(metadata => metadata.Name);
        IEnumerable<string?> actual = Search(pickerMetadata, swapped).Select(metadata => metadata.Name);

        Assert.NotEmpty(expected);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("binary text")]
    [InlineData("text binary")]
    public void Search_BinaryAndTextInAnyOrder_FindsAScriptNamedForBoth(string query)
    {
        ScriptMetadata[] items =
        [
            CreateMetadata("Binary to Decimal", "Converts binary values to decimal.", "decimal,binary,dec,bin", NoBias),
            CreateMetadata(TextToBinary, "Converts text to binary.", "text,binary,convert", NoBias),
            CreateMetadata("Count Lines", "Get the line count of your text", "count,length,size,line", NoBias)
        ];

        IReadOnlyList<ScriptMetadata> results = Search(items, query);

        Assert.Equal(TextToBinary, Assert.Single(results).Name);
    }

    [Fact]
    public void Search_WordsMatchingDifferentFields_Match()
    {
        ScriptMetadata[] items =
        [
            CreateMetadata("Format JSON", "Cleans documents", "prettify,indent", NoBias),
            CreateMetadata("Sort Lines", "Orders text", "sort,alphabet", NoBias)
        ];

        Assert.Equal(["Format JSON"], Search(items, "indent format").Select(metadata => metadata.Name));
        Assert.Equal(["Format JSON"], Search(items, "documents prettify").Select(metadata => metadata.Name));
    }

    [Theory]
    [InlineData("json qqqq")]
    [InlineData("qqqq json")]
    [InlineData("format json qqqq")]
    [InlineData("hash qqqq calculate")]
    public void Search_AWordMatchingNothing_ExcludesTheItem(string query)
    {
        Assert.Empty(Search(pickerMetadata, query));
    }

    [Theory]
    [InlineData("json", " json ")]
    [InlineData("json", "JSON")]
    [InlineData("base64", "\tBase64\n")]
    [InlineData("base46", " base46")]
    [InlineData("json", "json json")]
    public void Search_SingleWord_RanksLikeItsPaddedOrRepeatedForms(string plain, string variant)
    {
        IEnumerable<string?> expected = Search(pickerMetadata, plain).Select(metadata => metadata.Name);
        IEnumerable<string?> actual = Search(pickerMetadata, variant).Select(metadata => metadata.Name);

        Assert.NotEmpty(expected);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Search_QueryWithoutWords_ReturnsNothingWithoutReadingMetadata(string query)
    {
        int calls = 0;
        ScriptMetadata CountedMetadata(ScriptMetadata metadata)
        {
            calls++;
            return metadata;
        }

        IReadOnlyList<ScriptMetadata> results = ((IMetadataSearch)search).Search(pickerMetadata, CountedMetadata, query);

        Assert.Empty(results);
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Search_PaddedListAllQuery_ListsEverything()
    {
        IReadOnlyList<ScriptMetadata> results = Search(pickerMetadata, " " + FuseScriptSearch.ListAllQuery + " ");

        Assert.Equal(pickerMetadata.Length, results.Count);
    }

    [Fact]
    public void Search_PhraseInQueryOrder_RanksAboveScatteredMatchesEvenWithAHigherBias()
    {
        ScriptMetadata scattered = CreateMetadata("JSON Format", null, null, RaisedBias);
        ScriptMetadata phrase = CreateMetadata("Reformat JSON", null, null, NoBias);

        Assert.Equal([phrase, scattered], Search([scattered, phrase], "format json"));
        Assert.Equal([scattered, phrase], Search([phrase, scattered], "json format"));
    }

    [Fact]
    public void Search_PhraseAtTheStartOfTheName_RanksAbovePhraseLaterInTheName()
    {
        ScriptMetadata later = CreateMetadata("Reformat JSON", null, null, NoBias);
        ScriptMetadata exact = CreateMetadata(FormatJson, null, null, NoBias);

        Assert.Equal([exact, later], Search([later, exact], "format json"));
    }

    [Fact]
    public void Search_BiasStillOrdersItemsWithinTheSameRank()
    {
        ScriptMetadata plain = CreateMetadata(FormatJson, null, null, NoBias);
        ScriptMetadata favored = CreateMetadata(FormatJson, null, null, RaisedBias);

        Assert.Equal([favored, plain], Search([plain, favored], "json format"));
        Assert.Equal([favored, plain], Search([plain, favored], "format json"));
    }

    [Fact]
    public void Search_SingleVeryLongWord_ReturnsNothing()
    {
        string word = new('a', LongWordLength);

        Assert.Empty(Search([CreateMetadata(word, null, null, NoBias)], word));
        Assert.Empty(Search(pickerMetadata, "json " + word));
    }

    [Fact]
    public void Search_LongQueryOfShortWords_StillMatches()
    {
        IReadOnlyList<ScriptMetadata> results = Search(pickerMetadata, "remove duplicate lines");

        Assert.True("remove duplicate lines".Length > FuseScriptSearch.MaxQueryLength);
        Assert.Equal(RemoveDuplicateLines, results[0].Name);
    }

    [Fact]
    public void Search_WordCountAtTheLimit_Matches_AndOneMoreIsIgnored()
    {
        string[] words = ["alpha", "beta", "gamma", "delta", "epsilon", "zeta", "theta", "iota", "kappa"];
        ScriptMetadata[] items = [SpreadOverFields(words, WordsPerFieldForNine)];

        Assert.Equal(FuseScriptSearch.MaxQueryWordCount, words.Length - 1);
        Assert.Single(Search(items, string.Join(' ', words.Take(FuseScriptSearch.MaxQueryWordCount))));
        Assert.Empty(Search(items, string.Join(' ', words)));
    }

    [Fact]
    public void Search_HugePaste_ReturnsNothing()
    {
        string paste = string.Join(' ', Enumerable.Repeat("json format", 5000));

        Assert.Empty(Search(pickerMetadata, paste));
    }

    [Fact]
    public void Search_PhraseLongerThanOneBitapMask_StillMatchesTheWords()
    {
        string[] words = [.. Enumerable.Range(0, WordsForLongPhrase).Select(index => new string((char)('a' + index), LongPhraseWordLength))];
        ScriptMetadata[] items = [SpreadOverFields(words, WordsPerFieldForLongPhrase)];
        string query = string.Join(' ', words);

        Assert.True(query.Length > FusePattern.MaxLength);
        Assert.Single(Search(items, query));
    }

    private static IReadOnlyList<ScriptMetadata> LoadBuiltInMetadata()
    {
        return
        [
            .. Directory.GetFiles(ScriptTestPaths.BuiltInFolder, ScriptSearchPattern)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => ScriptMetadataParser.Parse(File.ReadAllText(path)))
        ];
    }

    // Bitap only matches near the start of a field, so long word lists are spread over name, tags and description.
    private static ScriptMetadata SpreadOverFields(IReadOnlyList<string> words, int wordsPerField)
    {
        string FieldText(int field)
        {
            return string.Join(' ', words.Skip(field * wordsPerField).Take(wordsPerField));
        }

        return CreateMetadata(FieldText(0), FieldText(2), FieldText(1), NoBias);
    }

    private static ScriptMetadata CreateMetadata(string? name, string? description, string? tags, double bias)
    {
        return new ScriptMetadata(name, description, tags, ToolAuthor, null, bias);
    }

    private IReadOnlyList<ScriptMetadata> Search(IReadOnlyList<ScriptMetadata> items, string query)
    {
        return ((IMetadataSearch)search).Search(items, metadata => metadata, query);
    }
}
