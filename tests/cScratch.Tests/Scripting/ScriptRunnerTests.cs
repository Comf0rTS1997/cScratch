using cScratch.Core.Scripting;

namespace cScratch.Tests.Scripting;

public sealed class ScriptRunnerTests : IDisposable
{
    private const int SmallOldSpaceMegabytes = 256;
    private const int SmallSoftHeapLimitMegabytes = 64;
    private const int StackUsageKilobytes = 512;
    private const string HogName = "Hog";
    private const string AllocateForever = "var a = []; while (true) { a.push('x'.repeat(1000) + Math.random()); }";
    private const string HogBody = "function main(s) { " + AllocateForever + " }";
    private const string UpcaseName = "Upcase";
    private const string UpcaseBody = "function main(s) { s.text = s.text.toUpperCase(); }";
    private const string HeapLimitError = "[" + HogName + "] Error: The V8 runtime has exceeded its memory limit";

    private static readonly ScriptEngineLimits smallHeap = new(SmallOldSpaceMegabytes, SmallSoftHeapLimitMegabytes, StackUsageKilobytes);

    private readonly ScriptTestEnvironment environment = new();
    private readonly List<ScriptMessage> messages = [];
    private readonly ScriptRunner runner;

    public ScriptRunnerTests()
    {
        runner = new ScriptRunner(new ScriptModuleLoader(environment.BuiltInFolder), new ScriptEngineFactory(smallHeap), ScriptTestHost.DefaultTimeout, messages.Add);
    }

    public void Dispose()
    {
        runner.DisposeRuntimes();
        environment.Dispose();
    }

    [Fact]
    public void Run_HeapLimitExceeded_PostsErrorAndRecreatesSharedRuntime()
    {
        Script upcase = CreateScript(UpcaseName, UpcaseBody);
        Script hog = CreateScript(HogName, HogBody);
        runner.Run(upcase, Input("a"));

        ScriptRunResult hogResult = runner.Run(hog, Input("x"));
        ScriptRunResult upcaseResult = runner.Run(upcase, Input("b"));

        Assert.Empty(hogResult.Replacements);
        Assert.Equal([new ScriptMessage(ScriptMessageKind.Error, HeapLimitError)], messages);
        Assert.Equal("B", Assert.Single(upcaseResult.Replacements).NewText);
    }

    [Fact]
    public void Run_HeapLimitExceededInSelectionMode_StopsAtFailingSelection()
    {
        Script hog = CreateScript(HogName, "function main(s) { if (s.text === 'b') { " + AllocateForever + " } s.text = s.text.toUpperCase(); }");
        ScriptInput input = new("a b c", [new ScriptTextSpan(0, 1), new ScriptTextSpan(2, 1), new ScriptTextSpan(4, 1)], 0);

        ScriptRunResult result = runner.Run(hog, input);

        Assert.Equal("A b c", ScriptTestHost.Apply(input.FullText, result));
        Assert.Equal([new ScriptMessage(ScriptMessageKind.Error, HeapLimitError)], messages);
    }

    private static ScriptInput Input(string text)
    {
        return new ScriptInput(text, [], text.Length);
    }

    private Script CreateScript(string name, string body)
    {
        string code = ScriptTestEnvironment.Source(name, body);
        return new Script(ScriptMetadataParser.Parse(code), code, Path.Combine(environment.UserFolder, name + ".js"), false);
    }
}
