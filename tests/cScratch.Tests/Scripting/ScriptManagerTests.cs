using cScratch.Core.Scripting;

namespace cScratch.Tests.Scripting;

public sealed class ScriptManagerTests : IDisposable
{
    private const string CounterName = "Counter";
    private const string CounterBody = "var runs = 0;\nfunction main(s) { runs++; s.text = String(runs); }";
    private const string UpcaseName = "Upcase";
    private const string UpcaseBody = "function main(s) { s.text = s.text.toUpperCase(); }";

    private readonly ScriptTestEnvironment environment = new();

    public void Dispose()
    {
        environment.Dispose();
    }

    [Fact]
    public async Task LoadAsync_OrdersBuiltInsThenUserScriptsByFileName()
    {
        WriteScript(environment.BuiltInFolder, "b.js", "B1");
        WriteScript(environment.BuiltInFolder, "A.js", "A1");
        WriteScript(environment.UserFolder, "c.js", "C2");
        WriteScript(environment.UserFolder, "a.js", "A2");
        ScriptTestHost host = environment.CreateHost();

        await host.Manager.LoadAsync();

        Assert.Equal(["A1", "B1", "A2", "C2"], host.Manager.Scripts.Select(script => script.Metadata.Name));
        Assert.Equal([true, true, false, false], host.Manager.Scripts.Select(script => script.IsBuiltIn));
        Assert.Empty(host.Messages);
    }

    [Fact]
    public async Task LoadAsync_SkipsHiddenAndNestedAndNonScriptFiles()
    {
        WriteScript(environment.UserFolder, "visible.js", "Visible");
        WriteScript(environment.UserFolder, ".dotted.js", "Dotted");
        string hidden = WriteScript(environment.UserFolder, "hidden.js", "Hidden");
        File.SetAttributes(hidden, FileAttributes.Hidden);
        WriteScript(environment.UserFolder, "notes.txt", "Text");
        WriteScript(environment.UserFolder, "nested/deep.js", "Deep");
        WriteScript(environment.LibraryFolder, "module.js", "Module");
        ScriptTestHost host = environment.CreateHost();

        await host.Manager.LoadAsync();

        Script script = Assert.Single(host.Manager.Scripts);
        Assert.Equal("Visible", script.Metadata.Name);
    }

    [Fact]
    public async Task LoadAsync_KeepsSourceAndPathWithoutEvaluating()
    {
        string body = "throw new Error('evaluated');\nfunction main(s) {}";
        string path = ScriptTestEnvironment.WriteFile(environment.UserFolder, "lazy.js", ScriptTestEnvironment.Source("Lazy", body));
        ScriptTestHost host = environment.CreateHost();

        await host.Manager.LoadAsync();

        Script script = Assert.Single(host.Manager.Scripts);
        Assert.Equal(path, script.FilePath);
        Assert.Equal(File.ReadAllText(path), script.Code);
        Assert.Empty(host.Messages);
    }

    [Fact]
    public async Task LoadAsync_UnparseableFile_IsSkippedAndReported()
    {
        WriteScript(environment.UserFolder, "good.js", "Good");
        ScriptTestEnvironment.WriteFile(environment.UserFolder, "bad.js", "function main(s) {}");
        ScriptTestHost host = environment.CreateHost();

        await host.Manager.LoadAsync();

        Assert.Equal("Good", Assert.Single(host.Manager.Scripts).Metadata.Name);
        ScriptMessage message = Assert.Single(host.Messages);
        Assert.Equal(ScriptMessageKind.Error, message.Kind);
        Assert.StartsWith("Couldn't load bad.js: ", message.Text);
    }

    [Fact]
    public async Task LoadAsync_MissingUserFolder_IsReported()
    {
        string missing = Path.Combine(environment.Root, "missing");
        ScriptTestHost host = new(environment.BuiltInFolder, missing, ScriptTestHost.DefaultTimeout);

        await host.Manager.LoadAsync();

        Assert.Equal([new ScriptMessage(ScriptMessageKind.Error, "Scripts folder not found: " + missing)], host.Messages);
    }

    [Fact]
    public async Task LoadAsync_WithoutUserFolder_LoadsBuiltInsOnly()
    {
        WriteScript(environment.BuiltInFolder, "only.js", "Only");
        ScriptTestHost host = new(environment.BuiltInFolder, null, ScriptTestHost.DefaultTimeout);

        await host.Manager.LoadAsync();

        Assert.Equal("Only", Assert.Single(host.Manager.Scripts).Metadata.Name);
        Assert.Empty(host.Messages);
    }

    [Fact]
    public async Task RunAsync_KeepsGlobalsBetweenRuns()
    {
        ScriptTestHost host = await LoadUserScriptAsync(CounterName, CounterBody);

        string first = await host.RunOnTextAsync(CounterName, "x");
        string second = await host.RunOnTextAsync(CounterName, "x");

        Assert.Equal("1", first);
        Assert.Equal("2", second);
    }

    [Fact]
    public async Task RunAsync_SetsLastScript()
    {
        ScriptTestHost host = await LoadUserScriptAsync(UpcaseName, UpcaseBody);
        Script script = host.GetScript(UpcaseName);

        Assert.Null(host.Manager.LastScript);
        await host.Manager.RunAsync(script, new ScriptInput("a", [], 0));

        Assert.Same(script, host.Manager.LastScript);
    }

    [Fact]
    public async Task ReloadAsync_ResetsStatePicksUpNewFilesAndPostsSuccess()
    {
        ScriptTestHost host = await LoadUserScriptAsync(CounterName, CounterBody);
        await host.RunOnTextAsync(CounterName, "x");
        WriteScript(environment.UserFolder, "z.js", "Added");

        await host.Manager.ReloadAsync();
        string afterReload = await host.RunOnTextAsync(CounterName, "x");

        Assert.Equal("1", afterReload);
        Assert.Equal([CounterName, "Added"], host.Manager.Scripts.Select(script => script.Metadata.Name));
        Assert.Equal([new ScriptMessage(ScriptMessageKind.Success, "Scripts reloaded.")], host.Messages);
    }

    [Fact]
    public async Task ReloadAsync_ClearsLastScript()
    {
        ScriptTestHost host = await LoadUserScriptAsync(UpcaseName, UpcaseBody);
        await host.RunAsync(UpcaseName, "a");

        await host.Manager.ReloadAsync();

        Assert.Null(host.Manager.LastScript);
    }

    [Fact]
    public async Task Search_DelegatesWithCurrentScripts()
    {
        ScriptTestHost host = await LoadUserScriptAsync(UpcaseName, UpcaseBody);

        IReadOnlyList<Script> results = host.Manager.Search("upc");

        Assert.Same(host.Manager.Scripts, host.Search.LastScripts);
        Assert.Equal("upc", host.Search.LastQuery);
        Assert.Equal(UpcaseName, Assert.Single(results).Metadata.Name);
    }

    [Fact]
    public async Task RunAsync_UnchangedText_ReturnsNoReplacements()
    {
        ScriptTestHost host = await LoadUserScriptAsync(UpcaseName, UpcaseBody);

        ScriptRunResult result = await host.RunAsync(UpcaseName, "ALREADY");

        Assert.Empty(result.Replacements);
    }

    [Fact]
    public async Task RunAsync_WithoutSelection_ReplacesWholeText()
    {
        ScriptTestHost host = await LoadUserScriptAsync(UpcaseName, UpcaseBody);

        ScriptRunResult result = await host.RunAsync(UpcaseName, "abc");

        Assert.Equal([new ScriptReplacement(new ScriptTextSpan(0, 3), "ABC")], result.Replacements);
    }

    [Fact]
    public async Task RunAsync_InsertAtCaret_InsertsSequentially()
    {
        ScriptTestHost host = await LoadUserScriptAsync("Inserter", "function main(s) { s.insert('1'); s.insert('2'); s.insert('3'); }");

        ScriptRunResult result = await host.Manager.RunAsync(host.GetScript("Inserter"), new ScriptInput("ab", [], 1));

        Assert.Equal("a123b", ScriptTestHost.Apply("ab", result));
    }

    [Fact]
    public async Task RunAsync_MultipleSelections_ReplacesEachInAscendingOrder()
    {
        ScriptTestHost host = await LoadUserScriptAsync(UpcaseName, UpcaseBody);
        ScriptInput input = new("one two three", [new ScriptTextSpan(8, 5), new ScriptTextSpan(4, 3), new ScriptTextSpan(0, 3)], 0);

        ScriptRunResult result = await host.Manager.RunAsync(host.GetScript(UpcaseName), input);

        Assert.Equal(
            [
                new ScriptReplacement(new ScriptTextSpan(0, 3), "ONE"),
                new ScriptReplacement(new ScriptTextSpan(4, 3), "TWO"),
                new ScriptReplacement(new ScriptTextSpan(8, 5), "THREE")
            ],
            result.Replacements);
    }

    [Fact]
    public async Task RunAsync_SelectionMode_IgnoresFullTextWrites()
    {
        ScriptTestHost host = await LoadUserScriptAsync("Writer", "function main(s) { s.fullText = 'gone'; s.text = s.fullText.length + ''; }");
        ScriptInput input = new("keep this", [new ScriptTextSpan(5, 4)], 0);

        ScriptRunResult result = await host.Manager.RunAsync(host.GetScript("Writer"), input);

        Assert.Equal("keep 4", ScriptTestHost.Apply(input.FullText, result));
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(-1, 1)]
    [InlineData(2, -1)]
    public async Task RunAsync_InvalidSelections_Throws(int start, int length)
    {
        ScriptTestHost host = await LoadUserScriptAsync(UpcaseName, UpcaseBody);
        ScriptInput input = new("abc", [new ScriptTextSpan(start, length)], 0);

        await Assert.ThrowsAsync<ArgumentException>(() => host.Manager.RunAsync(host.GetScript(UpcaseName), input));
    }

    [Fact]
    public async Task RunAsync_OverlappingSelections_Throws()
    {
        ScriptTestHost host = await LoadUserScriptAsync(UpcaseName, UpcaseBody);
        ScriptInput input = new("abcdef", [new ScriptTextSpan(0, 3), new ScriptTextSpan(2, 2)], 0);

        await Assert.ThrowsAsync<ArgumentException>(() => host.Manager.RunAsync(host.GetScript(UpcaseName), input));
    }

    [Fact]
    public async Task RunAsync_ConcurrentCalls_AreSerialized()
    {
        const int runCount = 20;
        ScriptTestHost host = await LoadUserScriptAsync(CounterName, CounterBody);

        string[] results = await Task.WhenAll(Enumerable.Range(0, runCount).Select(_ => host.RunOnTextAsync(CounterName, "x")));

        Assert.Equal(Enumerable.Range(1, runCount), results.Select(int.Parse).Order());
    }

    private static string WriteScript(string folder, string relativePath, string name)
    {
        return ScriptTestEnvironment.WriteFile(folder, relativePath, ScriptTestEnvironment.Source(name, "function main(s) {}"));
    }

    private async Task<ScriptTestHost> LoadUserScriptAsync(string name, string body)
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, name.ToLowerInvariant() + ".js", ScriptTestEnvironment.Source(name, body));
        ScriptTestHost host = environment.CreateHost();
        await host.Manager.LoadAsync();
        Assert.Empty(host.Messages);
        return host;
    }
}
