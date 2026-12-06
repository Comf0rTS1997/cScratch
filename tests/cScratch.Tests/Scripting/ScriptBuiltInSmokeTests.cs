using cScratch.Core.Scripting;
using Xunit.Abstractions;

namespace cScratch.Tests.Scripting;

public sealed class ScriptBuiltInSmokeTests
{
    private const string NeutralInput = "hello world";
    private const string ScriptSearchPattern = "*.js";

    // These throw on input that is not JSON or numbers under JavaScriptCore as well.
    private static readonly HashSet<string> scriptsThatThrowOnNeutralInput = ["MinifyJSON.js", "SumAll.js"];

    private readonly ITestOutputHelper output;

    public ScriptBuiltInSmokeTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    public static TheoryData<string> BuiltInScriptFileNames()
    {
        TheoryData<string> data = [];
        foreach (string path in Directory.EnumerateFiles(ScriptTestPaths.BuiltInFolder, ScriptSearchPattern))
        {
            data.Add(Path.GetFileName(path));
        }

        return data;
    }

    [Fact]
    public async Task LoadAsync_LoadsEveryBuiltInScriptWithMetadata()
    {
        ScriptTestHost host = ScriptTestHost.ForBuiltIns();

        await host.Manager.LoadAsync();

        Assert.Empty(host.Messages);
        Assert.Equal(Directory.GetFiles(ScriptTestPaths.BuiltInFolder, ScriptSearchPattern).Length, host.Manager.Scripts.Count);
        Assert.All(host.Manager.Scripts, script => Assert.False(string.IsNullOrWhiteSpace(script.Metadata.Name)));
    }

    [Theory]
    [MemberData(nameof(BuiltInScriptFileNames))]
    public async Task Run_BuiltInScriptOnNeutralInput_Completes(string fileName)
    {
        ScriptTestHost host = ScriptTestHost.ForBuiltIns();
        await host.Manager.LoadAsync();
        Script script = host.Manager.Scripts.Single(candidate => Path.GetFileName(candidate.FilePath) == fileName);

        ScriptRunResult result = await host.Manager.RunAsync(script, new ScriptInput(NeutralInput, [], NeutralInput.Length));

        foreach (ScriptMessage message in host.Messages)
        {
            output.WriteLine($"{message.Kind}: {message.Text}");
        }

        output.WriteLine("Result: " + ScriptTestHost.Apply(NeutralInput, result));
        string uncaughtPrefix = "[" + script.Metadata.Name + "] Error: ";
        bool threw = host.Messages.Any(message => message.Text.StartsWith(uncaughtPrefix, StringComparison.Ordinal));
        Assert.Equal(scriptsThatThrowOnNeutralInput.Contains(fileName), threw);
    }
}
