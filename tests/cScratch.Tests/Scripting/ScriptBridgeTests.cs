using cScratch.Core.Scripting;

namespace cScratch.Tests.Scripting;

public sealed class ScriptBridgeTests : IDisposable
{
    private const string ScriptName = "Bridged";
    private const string ScriptFileName = "bridged.js";

    private readonly ScriptTestEnvironment environment = new();

    public void Dispose()
    {
        environment.Dispose();
    }

    [Theory]
    [InlineData("s.text = 5;", "5")]
    [InlineData("s.text = null;", "")]
    [InlineData("s.text = undefined;", "")]
    [InlineData("s.text = { toString() { return 'obj'; } };", "obj")]
    [InlineData("s.text = 'a'; s.text = s.text + 'b';", "ab")]
    [InlineData("s.text = s.text; s.text = s.text + '!';", "input!")]
    [InlineData("s.text = s.text.toUpperCase() + (s.text === s.fullText);", "INPUTtrue")]
    [InlineData("s.isSelection = true; s.text = String(s.isSelection);", "false")]
    [InlineData("s.text = [typeof s.text, typeof s.selection, s.selection === null].join();", "string,object,true")]
    [InlineData("s.text = Object.getOwnPropertyNames(s).sort().join();", "fullText,insert,isSelection,postError,postInfo,selection,text")]
    [InlineData("s.text = typeof require() + ',' + typeof require(null);", "undefined,undefined")]
    public async Task Run_StateObject_BehavesLikeScriptExecution(string body, string expected)
    {
        ScriptTestHost host = await LoadAsync("function main(s) { " + body + " }");

        string result = await host.RunOnTextAsync(ScriptName, "input");

        Assert.Equal(expected, result);
        Assert.Empty(host.Messages);
    }

    [Fact]
    public async Task Run_InsertThenRead_SeesInsertedText()
    {
        ScriptTestHost host = await LoadAsync("function main(s) { s.insert('X'); s.insert('Y'); s.text = s.fullText + '!'; }");

        ScriptRunResult result = await host.Manager.RunAsync(host.GetScript(ScriptName), new ScriptInput("ab", [], 1));

        Assert.Equal("aXYb!", ScriptTestHost.Apply("ab", result));
    }

    [Fact]
    public async Task Run_PostWithNonStringValues_ForwardsConvertedText()
    {
        ScriptTestHost host = await LoadAsync("function main(s) { s.postInfo(42); s.postInfo(); s.postError(null); }");

        await host.RunAsync(ScriptName, "x");

        Assert.Equal(
            [
                new ScriptMessage(ScriptMessageKind.Info, "42"),
                new ScriptMessage(ScriptMessageKind.Info, string.Empty),
                new ScriptMessage(ScriptMessageKind.Error, string.Empty)
            ],
            host.Messages);
    }

    [Fact]
    public async Task Run_SelectionMode_EachExecutionSeesOriginalFullText()
    {
        ScriptTestHost host = await LoadAsync("function main(s) { s.text = s.text + s.fullText.length + s.isSelection; s.fullText = ''; }");
        ScriptInput input = new("one two", [new ScriptTextSpan(0, 3), new ScriptTextSpan(4, 3)], 0);

        ScriptRunResult result = await host.Manager.RunAsync(host.GetScript(ScriptName), input);

        Assert.Equal("one7true two7true", ScriptTestHost.Apply(input.FullText, result));
    }

    [Fact]
    public async Task Run_ScriptShadowingBuiltIns_StillGetsWorkingState()
    {
        ScriptTestHost host = await LoadAsync("String = null; Object = null; eval = null;\nfunction main(s) { s.text = 'ok' + s.isSelection; }");

        string result = await host.RunOnTextAsync(ScriptName, "x");

        Assert.Equal("okfalse", result);
        Assert.Empty(host.Messages);
    }

    [Fact]
    public async Task Run_DeepButFiniteRecursion_Completes()
    {
        ScriptTestHost host = await LoadAsync("function depth(n) { return n === 0 ? 0 : 1 + depth(n - 1); }\nfunction main(s) { s.text = String(depth(5000)); }");

        string result = await host.RunOnTextAsync(ScriptName, "x");

        Assert.Equal("5000", result);
        Assert.Empty(host.Messages);
    }

    [Fact]
    public async Task Require_UnreadableModule_ThrowsCatchableError()
    {
        string modulePath = ScriptTestEnvironment.WriteFile(environment.UserFolder, "lib/locked.js", "module.exports = 1;");
        ScriptTestHost host = await LoadAsync("function main(s) { try { require('lib/locked'); s.text = 'loaded'; } catch (e) { s.text = e.message; } }");

        string result;
        using (new FileStream(modulePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            result = await host.RunOnTextAsync(ScriptName, "x");
        }

        Assert.StartsWith("Couldn't read module locked.js: ", result);
    }

    private async Task<ScriptTestHost> LoadAsync(string body)
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, ScriptFileName, ScriptTestEnvironment.Source(ScriptName, body));
        ScriptTestHost host = environment.CreateHost();
        await host.Manager.LoadAsync();
        Assert.Empty(host.Messages);
        return host;
    }
}
