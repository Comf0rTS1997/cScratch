using cScratch.Core.Scripting;

namespace cScratch.Tests.Scripting;

public sealed class ScriptRequireTests : IDisposable
{
    private const string ScriptName = "Requirer";
    private const string ScriptFileName = "requirer.js";
    private const string Base64LibraryFileName = "base64.js";
    private const string Undefined = "undefined";

    private readonly ScriptTestEnvironment environment = new();

    public void Dispose()
    {
        environment.Dispose();
    }

    [Fact]
    public async Task Require_BuiltInModule_FromBuiltInScript_Works()
    {
        environment.CopyBuiltInLibrary(Base64LibraryFileName);
        WriteBuiltInScript("const { encode } = require('@cscratch/base64');\nfunction main(s) { s.text = encode(s.text); }");

        string result = await RunAsync("hello");

        Assert.Equal("aGVsbG8=", result);
    }

    [Fact]
    public async Task Require_BuiltInModuleWithExtension_FromUserScript_Works()
    {
        environment.CopyBuiltInLibrary(Base64LibraryFileName);
        WriteUserScript("const { decode } = require('@cscratch/base64.js');\nfunction main(s) { s.text = decode(s.text); }");

        string result = await RunAsync("aGVsbG8=");

        Assert.Equal("hello", result);
    }

    [Fact]
    public async Task Require_NonBuiltInPath_FromBuiltInScript_ReturnsUndefined()
    {
        ScriptTestEnvironment.WriteFile(environment.LibraryFolder, "helper.js", "module.exports = 'leaked';");
        WriteBuiltInScript("const helper = require('lib/helper');\nfunction main(s) { s.text = typeof helper; }");

        string result = await RunAsync("x");

        Assert.Equal(Undefined, result);
    }

    [Fact]
    public async Task Require_SiblingModule_FromUserScript_ReturnsExports()
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, "greeting.js", "module.exports = 'Hello World';");
        WriteUserScript("const greeting = require('greeting');\nfunction main(s) { s.text = greeting; }");

        string result = await RunAsync("x");

        Assert.Equal("Hello World", result);
    }

    [Fact]
    public async Task Require_NestedModule_ResolvesAgainstScriptFolder()
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, "lib/deepModule.js", "exports.value = 'deep';");
        ScriptTestEnvironment.WriteFile(
            environment.UserFolder,
            "lib/shallowModule.js",
            "module.exports = { deep: require('lib/deepModule').value, relative: typeof require('deepModule') };");
        WriteUserScript("const m = require('lib/shallowModule');\nfunction main(s) { s.text = m.deep + ',' + m.relative; }");

        string result = await RunAsync("x");

        Assert.Equal("deep," + Undefined, result);
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("lib/../../outside.js")]
    public async Task Require_PathEscapingUserFolder_ReturnsUndefined(string path)
    {
        ScriptTestEnvironment.WriteFile(environment.Root, "outside.js", "module.exports = 'escaped';");
        WriteUserScript("const m = require('" + path + "');\nfunction main(s) { s.text = typeof m; }");

        string result = await RunAsync("x");

        Assert.Equal(Undefined, result);
    }

    [Fact]
    public async Task Require_AbsolutePathOutsideUserFolder_ReturnsUndefined()
    {
        string outside = ScriptTestEnvironment.WriteFile(environment.Root, "outside.js", "module.exports = 'escaped';");
        string escaped = outside.Replace("\\", "\\\\", StringComparison.Ordinal);
        WriteUserScript("const m = require('" + escaped + "');\nfunction main(s) { s.text = typeof m; }");

        string result = await RunAsync("x");

        Assert.Equal(Undefined, result);
    }

    [Fact]
    public async Task Require_BuiltInPathEscapingLibrary_ReturnsUndefined()
    {
        ScriptTestEnvironment.WriteFile(environment.Root, "outside.js", "module.exports = 'escaped';");
        WriteUserScript("const m = require('@cscratch/../../outside');\nfunction main(s) { s.text = typeof m; }");

        string result = await RunAsync("x");

        Assert.Equal(Undefined, result);
    }

    [Fact]
    public async Task Require_MissingModule_ReturnsUndefined()
    {
        WriteUserScript("const m = require('nope/missing');\nfunction main(s) { s.text = typeof m; }");

        string result = await RunAsync("x");

        Assert.Equal(Undefined, result);
    }

    [Fact]
    public async Task Require_SameModuleTwice_EvaluatesEachTime()
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, "lib/counter.js", "globalThis.loads = (globalThis.loads || 0) + 1;\nmodule.exports = {};");
        WriteUserScript("const a = require('lib/counter');\nconst b = require('lib/counter');\nfunction main(s) { s.text = (a !== b) + ',' + loads; }");

        string result = await RunAsync("x");

        Assert.Equal("true,2", result);
    }

    [Fact]
    public async Task Require_ModuleThrows_ErrorIsCatchableByScript()
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, "lib/broken.js", "throw new Error('broken module');");
        WriteUserScript("let caught = '';\ntry { require('lib/broken'); } catch (e) { caught = e.message; }\nfunction main(s) { s.text = caught; }");

        string result = await RunAsync("x");

        Assert.Equal("broken module", result);
    }

    private void WriteBuiltInScript(string body)
    {
        ScriptTestEnvironment.WriteFile(environment.BuiltInFolder, ScriptFileName, ScriptTestEnvironment.Source(ScriptName, body));
    }

    private void WriteUserScript(string body)
    {
        ScriptTestEnvironment.WriteFile(environment.UserFolder, ScriptFileName, ScriptTestEnvironment.Source(ScriptName, body));
    }

    private async Task<string> RunAsync(string text)
    {
        ScriptTestHost host = environment.CreateHost();
        await host.Manager.LoadAsync();
        host.ClearMessages();

        string result = await host.RunOnTextAsync(ScriptName, text);

        Assert.Empty(host.Messages);
        return result;
    }
}
