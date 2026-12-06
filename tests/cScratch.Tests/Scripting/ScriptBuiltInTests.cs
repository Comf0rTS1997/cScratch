using System.Diagnostics;
using cScratch.Core.Scripting;

namespace cScratch.Tests.Scripting;

public sealed class ScriptBuiltInTests
{
    private const int PathologicalInputLength = 100_000;
    private static readonly TimeSpan pathologicalInputBudget = TimeSpan.FromSeconds(10);

    [Theory]
    [InlineData("Base64 Encode", "hello", "aGVsbG8=")]
    [InlineData("Base64 Decode", "aGVsbG8=", "hello")]
    [InlineData("Upcase", "Hello World", "HELLO WORLD")]
    [InlineData("Downcase", "Hello World", "hello world")]
    [InlineData("MD5 Checksum", "hello", "5d41402abc4b2a76b9719d911017c592")]
    [InlineData("SHA256 Hash", "hello", "2cf24dba5fb0a30e26e83b2ac5b9e29e1b161e5c1fa7425e73043362938b9824")]
    [InlineData("Format JSON", "{\"a\":1,\"b\":[1,2]}", "{\n  \"a\": 1,\n  \"b\": [\n    1,\n    2\n  ]\n}")]
    [InlineData("Minify JSON", "{\n  \"a\": 1,\n  \"b\": [ 1, 2 ]\n}", "{\"a\":1,\"b\":[1,2]}")]
    [InlineData("JSON to YAML", "{\"a\":1,\"b\":[\"one\",\"two\"]}", "a: 1\nb:\n  - one\n  - two\n")]
    [InlineData("YAML to JSON", "a: 1\nb:\n  - x\n", "{\n  \"a\": 1,\n  \"b\": [\n    \"x\"\n  ]\n}")]
    [InlineData("CSV to JSON", "name,age\nBob,30", "[\n  {\n    \"name\": \"Bob\",\n    \"age\": \"30\"\n  }\n]")]
    [InlineData("URL Encode", "a b&c=d/é", "a%20b%26c%3Dd%2F%C3%A9")]
    [InlineData("URL Decode", "a%20b%26c%3Dd%2F%C3%A9", "a b&c=d/é")]
    [InlineData("HTML Encode", "<b>&</b>", "&#x3C;b&#x3E;&#x26;&#x3C;/b&#x3E;")]
    [InlineData("Camel Case", "Hello big-world", "helloBigWorld")]
    [InlineData("Mocking Case (Sponge Case)", "Mocking Text", "mOcKiNg tExT")]
    [InlineData("Mocking Case (Sponge Case)", "a😀bc", "a😀bC")]
    [InlineData("Sort lines", "banana\napple\ncherry", "apple\nbanana\ncherry")]
    [InlineData("Trim", "  padded \n", "padded")]
    [InlineData("Natural Sort Lines", "a10\na2\na1", "a1\na2\na10")]
    [InlineData("Date to UTC", "1592528490", "Fri, 19 Jun 2020 01:01:30 GMT")]
    [InlineData("Sort JSON", "{\"b\":1,\"a\":{\"d\":1,\"c\":2}}", "{\n  \"a\": {\n    \"c\": 2,\n    \"d\": 1\n  },\n  \"b\": 1\n}")]
    public async Task Run_BuiltInScript_ProducesExpectedText(string name, string input, string expected)
    {
        ScriptTestHost host = await LoadBuiltInsAsync();

        string result = await host.RunOnTextAsync(name, input);

        Assert.Equal(expected, result);
        Assert.Empty(host.Messages);
    }

    [Fact]
    public async Task Run_CountLines_PostsInfoWithoutChangingText()
    {
        ScriptTestHost host = await LoadBuiltInsAsync();

        ScriptRunResult result = await host.RunAsync("Count Lines", "a\nb\nc");

        Assert.Empty(result.Replacements);
        Assert.Equal([new ScriptMessage(ScriptMessageKind.Info, "3 lines")], host.Messages);
    }

    [Fact]
    public async Task Run_FormatJsonOnInvalidInput_PostsErrorAndKeepsText()
    {
        ScriptTestHost host = await LoadBuiltInsAsync();

        ScriptRunResult result = await host.RunAsync("Format JSON", "not json");

        Assert.Empty(result.Replacements);
        Assert.Equal([new ScriptMessage(ScriptMessageKind.Error, "Invalid JSON")], host.Messages);
    }

    [Theory]
    [InlineData("  {\"a\":1}  ", "{\n  \"a\": 1\n}")]
    [InlineData("123", "123")]
    [InlineData("abc {\"a\":1,\"b\":[1,2]}", "abc\n{\n  \"a\": 1,\n  \"b\": [\n    1,\n    2\n  ]\n}")]
    [InlineData("{\"a\":1} tail", "{\n  \"a\": 1\n}\ntail")]
    [InlineData("abc {\"a\":1} tail", "abc\n{\n  \"a\": 1\n}\ntail")]
    [InlineData("a {\"a\":1} and {\"b\":2} end", "a\n{\n  \"a\": 1\n}\nand\n{\n  \"b\": 2\n}\nend")]
    [InlineData("{\"a\":1} {\"b\":2}", "{\n  \"a\": 1\n}\n{\n  \"b\": 2\n}")]
    [InlineData("ids: [1,2]", "ids:\n[\n  1,\n  2\n]")]
    [InlineData("[INFO] {\"a\":1}", "[INFO]\n{\n  \"a\": 1\n}")]
    [InlineData("[INFO] {name} {\"a\":1} [x]", "[INFO] {name}\n{\n  \"a\": 1\n}\n[x]")]
    [InlineData("[INFO {\"a\":1}]", "[INFO\n{\n  \"a\": 1\n}\n]")]
    [InlineData("abc {\"a\":\"}\"}", "abc\n{\n  \"a\": \"}\"\n}")]
    [InlineData("abc {\"a\":\"x\\\"}y\"}", "abc\n{\n  \"a\": \"x\\\"}y\"\n}")]
    [InlineData("abc\n{\"a\":1}\nend", "abc\n{\n  \"a\": 1\n}\nend")]
    [InlineData("x:\n{\n \"a\": 1\n}\ny", "x:\n{\n  \"a\": 1\n}\ny")]
    [InlineData("abc \t {\"a\":1}", "abc\n{\n  \"a\": 1\n}")]
    [InlineData("one {\"a\":1}\ntwo {\"b\":2}", "one\n{\n  \"a\": 1\n}\ntwo\n{\n  \"b\": 2\n}")]
    [InlineData("x {\"a\":{\"b\":[1]}}", "x\n{\n  \"a\": {\n    \"b\": [\n      1\n    ]\n  }\n}")]
    [InlineData("{ oops {\"a\":1}", "{ oops\n{\n  \"a\": 1\n}")]
    [InlineData("don't \"quote {\"a\":1}", "don't \"quote\n{\n  \"a\": 1\n}")]
    public async Task Run_FormatJson_FormatsJsonFoundInsideText(string input, string expected)
    {
        ScriptTestHost host = await LoadBuiltInsAsync();

        string result = await host.RunOnTextAsync("Format JSON", input);

        Assert.Equal(expected, result);
        Assert.Empty(host.Messages);
    }

    [Theory]
    [InlineData("[INFO] {name}")]
    [InlineData("count 42 and true \"text\"")]
    [InlineData("{ unbalanced")]
    [InlineData("} stray ]")]
    public async Task Run_FormatJsonWithoutAnyJson_PostsErrorAndKeepsText(string input)
    {
        ScriptTestHost host = await LoadBuiltInsAsync();

        ScriptRunResult result = await host.RunAsync("Format JSON", input);

        Assert.Equal(input, ScriptTestHost.Apply(input, result));
        Assert.Equal([new ScriptMessage(ScriptMessageKind.Error, "Invalid JSON")], host.Messages);
    }

    [Fact]
    public async Task Run_FormatJsonInSelectionMode_FormatsOnlyTheSelectedSpan()
    {
        ScriptTestHost host = await LoadBuiltInsAsync();
        const string selected = "abc {\"a\":1}";
        const string fullText = "keep {\"x\":1} | " + selected + " | keep";
        ScriptInput input = new(fullText, [new ScriptTextSpan(fullText.IndexOf(selected, StringComparison.Ordinal), selected.Length)], 0);

        ScriptRunResult result = await host.Manager.RunAsync(host.GetScript("Format JSON"), input);

        Assert.Equal("keep {\"x\":1} | abc\n{\n  \"a\": 1\n} | keep", ScriptTestHost.Apply(fullText, result));
        Assert.Empty(host.Messages);
    }

    [Fact]
    public Task Run_FormatJsonOnManyUnclosedBraces_FailsFast()
    {
        return AssertFormatJsonRejectsQuicklyAsync(new string('{', PathologicalInputLength));
    }

    [Fact]
    public Task Run_FormatJsonOnVeryDeepBalancedBrackets_FailsFast()
    {
        return AssertFormatJsonRejectsQuicklyAsync(new string('[', PathologicalInputLength) + new string(']', PathologicalInputLength));
    }

    [Fact]
    public Task Run_FormatJsonOnDeeplyNestedInvalidContent_FailsFast()
    {
        return AssertFormatJsonRejectsQuicklyAsync(new string('[', PathologicalInputLength / 2) + "x" + new string(']', PathologicalInputLength / 2));
    }

    [Fact]
    public Task Run_FormatJsonOnLongProseWithManyBrackets_FailsFast()
    {
        return AssertFormatJsonRejectsQuicklyAsync(string.Concat(Enumerable.Repeat("[INFO] {name} \"quoted\" [x] (y)\n", PathologicalInputLength / 2)));
    }

    [Fact]
    public async Task Run_SelectionMode_ReplacesOnlySelectedSpan()
    {
        ScriptTestHost host = await LoadBuiltInsAsync();
        ScriptInput input = new("hello world", [new ScriptTextSpan(6, 5)], 0);

        ScriptRunResult result = await host.Manager.RunAsync(host.GetScript("Upcase"), input);

        Assert.Equal([new ScriptReplacement(new ScriptTextSpan(6, 5), "WORLD")], result.Replacements);
    }

    [Fact]
    public async Task Run_SelectionModeWithModule_TransformsEachSpan()
    {
        ScriptTestHost host = await LoadBuiltInsAsync();
        ScriptInput input = new("hello | hello", [new ScriptTextSpan(0, 5), new ScriptTextSpan(8, 5)], 0);

        ScriptRunResult result = await host.Manager.RunAsync(host.GetScript("Base64 Encode"), input);

        Assert.Equal("aGVsbG8= | aGVsbG8=", ScriptTestHost.Apply(input.FullText, result));
    }

    private static async Task AssertFormatJsonRejectsQuicklyAsync(string input)
    {
        ScriptTestHost host = await LoadBuiltInsAsync();
        Stopwatch stopwatch = Stopwatch.StartNew();

        ScriptRunResult result = await host.RunAsync("Format JSON", input);

        stopwatch.Stop();
        Assert.Empty(result.Replacements);
        Assert.Equal([new ScriptMessage(ScriptMessageKind.Error, "Invalid JSON")], host.Messages);
        Assert.True(stopwatch.Elapsed < pathologicalInputBudget, $"Took {stopwatch.Elapsed}.");
    }

    private static async Task<ScriptTestHost> LoadBuiltInsAsync()
    {
        ScriptTestHost host = ScriptTestHost.ForBuiltIns();
        await host.Manager.LoadAsync();
        Assert.Empty(host.Messages);
        return host;
    }
}
