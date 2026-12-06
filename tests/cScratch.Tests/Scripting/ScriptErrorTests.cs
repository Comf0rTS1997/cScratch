using cScratch.Core.Scripting;

namespace cScratch.Tests.Scripting;

public sealed class ScriptErrorTests : IDisposable
{
    private const string ScriptName = "Faulty";
    private const string ScriptFileName = "faulty.js";
    private const string ErrorPrefix = "[" + ScriptName + "] Error: ";

    private static readonly TimeSpan shortTimeout = TimeSpan.FromMilliseconds(300);

    private readonly ScriptTestEnvironment environment = new();

    public void Dispose()
    {
        environment.Dispose();
    }

    [Fact]
    public async Task Run_ThrowingScript_PostsPrefixedError()
    {
        ScriptTestHost host = await LoadAsync("function main(s) { throw new Error('boom'); }");

        ScriptRunResult result = await host.RunAsync(ScriptName, "text");

        Assert.Empty(result.Replacements);
        Assert.Equal([Error(ErrorPrefix + "Error: boom")], host.Messages);
    }

    [Fact]
    public async Task Run_TypeError_UsesJavaScriptErrorName()
    {
        ScriptTestHost host = await LoadAsync("function main(s) { null.x; }");

        await host.RunAsync(ScriptName, "text");

        ScriptMessage message = Assert.Single(host.Messages);
        Assert.StartsWith(ErrorPrefix + "TypeError: ", message.Text);
    }

    [Fact]
    public async Task Run_ScriptWithoutName_UsesUnknownScript()
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, ScriptFileName, "/** { \"api\": 1 } **/\nfunction main(s) { throw 'oops'; }");
        ScriptTestHost host = environment.CreateHost();
        await host.Manager.LoadAsync();
        Script script = Assert.Single(host.Manager.Scripts);

        await host.Manager.RunAsync(script, new ScriptInput("text", [], 0));

        Assert.Equal([Error("[Unknown script] Error: oops")], host.Messages);
    }

    [Fact]
    public async Task Run_ThrowAfterEdit_KeepsPartialEdit()
    {
        ScriptTestHost host = await LoadAsync("function main(s) { s.text = 'partial'; throw new Error('late'); }");

        string result = await host.RunOnTextAsync(ScriptName, "text");

        Assert.Equal("partial", result);
        Assert.Equal([Error(ErrorPrefix + "Error: late")], host.Messages);
    }

    [Fact]
    public async Task Run_ScriptWithoutMain_PostsError()
    {
        ScriptTestHost host = await LoadAsync("var notMain = 1;");

        ScriptRunResult result = await host.RunAsync(ScriptName, "text");

        Assert.Empty(result.Replacements);
        Assert.Equal([Error(ErrorPrefix + "TypeError: main is not a function")], host.Messages);
    }

    [Fact]
    public async Task Run_SyntaxError_PostsError()
    {
        ScriptTestHost host = await LoadAsync("function main(s) {");

        await host.RunAsync(ScriptName, "text");

        ScriptMessage message = Assert.Single(host.Messages);
        Assert.StartsWith(ErrorPrefix + "SyntaxError: ", message.Text);
    }

    [Fact]
    public async Task Run_EvaluationFailure_IsRetriedOnNextRun()
    {
        ScriptTestHost host = await LoadAsync("throw new Error('init failed');\nfunction main(s) { s.text = 'ran'; }");

        ScriptRunResult first = await host.RunAsync(ScriptName, "text");
        ScriptRunResult second = await host.RunAsync(ScriptName, "text");

        Assert.Empty(first.Replacements);
        Assert.Empty(second.Replacements);
        Assert.Equal([Error(ErrorPrefix + "Error: init failed"), Error(ErrorPrefix + "Error: init failed")], host.Messages);
    }

    [Fact]
    public async Task Run_InfiniteLoop_TimesOut()
    {
        ScriptTestHost host = await LoadAsync("function main(s) { while (true) {} }", shortTimeout);

        ScriptRunResult result = await host.RunAsync(ScriptName, "text");

        Assert.Empty(result.Replacements);
        Assert.Equal([Error(ErrorPrefix + "Script timed out after 0.3 seconds.")], host.Messages);
    }

    [Fact]
    public async Task Run_InfiniteLoopAtTopLevel_TimesOut()
    {
        ScriptTestHost host = await LoadAsync("while (true) {}\nfunction main(s) {}", shortTimeout);

        await host.RunAsync(ScriptName, "text");

        Assert.Equal([Error(ErrorPrefix + "Script timed out after 0.3 seconds.")], host.Messages);
    }

    [Fact]
    public async Task Run_LoopingRequire_StillTimesOut()
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, "lib/empty.js", "module.exports = 1;");
        ScriptTestHost host = await LoadAsync("function main(s) { while (true) { require('lib/empty'); } }", shortTimeout);

        await host.RunAsync(ScriptName, "text");

        Assert.Equal([Error(ErrorPrefix + "Script timed out after 0.3 seconds.")], host.Messages);
    }

    [Fact]
    public async Task Run_AfterTimeout_RuntimeKeepsWorking()
    {
        ScriptTestHost host = await LoadAsync("var runs = 0;\nfunction main(s) { runs++; if (s.text === 'loop') { while (true) {} } s.text = String(runs); }", shortTimeout);

        await host.RunAsync(ScriptName, "loop");
        string result = await host.RunOnTextAsync(ScriptName, "text");

        Assert.Equal("2", result);
        Assert.Single(host.Messages);
    }

    [Fact]
    public async Task Run_InfiniteRecursion_PostsError()
    {
        ScriptTestHost host = await LoadAsync("function f() { return f(); }\nfunction main(s) { f(); }");

        await host.RunAsync(ScriptName, "text");

        ScriptMessage message = Assert.Single(host.Messages);
        Assert.Equal(ErrorPrefix + "RangeError: Maximum call stack size exceeded", message.Text);
    }

    [Fact]
    public async Task Run_PostErrorAndPostInfo_ForwardTextAsGiven()
    {
        ScriptTestHost host = await LoadAsync("function main(s) { s.postInfo('note'); s.postError('Invalid XML'); }");

        await host.RunAsync(ScriptName, "text");

        Assert.Equal([new ScriptMessage(ScriptMessageKind.Info, "note"), Error("Invalid XML")], host.Messages);
    }

    private static ScriptMessage Error(string text)
    {
        return new ScriptMessage(ScriptMessageKind.Error, text);
    }

    private Task<ScriptTestHost> LoadAsync(string body)
    {
        return LoadAsync(body, ScriptTestHost.DefaultTimeout);
    }

    private async Task<ScriptTestHost> LoadAsync(string body, TimeSpan timeout)
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, ScriptFileName, ScriptTestEnvironment.Source(ScriptName, body));
        ScriptTestHost host = environment.CreateHost(timeout);
        await host.Manager.LoadAsync();
        Assert.Empty(host.Messages);
        return host;
    }
}
