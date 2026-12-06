using cScratch.Core.Scripting;
using cScratch.Tests.Scripting;

namespace cScratch.Tests.Privacy;

/// <summary>Proves that neither built-in nor user scripts can reach the network or load code from a remote or UNC location.</summary>
public sealed class PrivacyScriptSandboxTests : IDisposable
{
    private const string ScriptName = "Prober";
    private const string ScriptFileName = "prober.js";
    private const string InputText = "x";
    private const string Undefined = "undefined";
    private const string RejectedPrefix = "rejected:";
    private const string UncPrefix = @"\\";
    private const double NoBias = 0;
    private const string NetworkGlobalPattern = "fetch|xmlhttp|websocket|socket|http|beacon|eventsource|navigator|worker|importscripts|webtransport|^host$|^clr$|^xhost$";

    private static readonly string[] networkGlobals =
        ["fetch", "XMLHttpRequest", "WebSocket", "EventSource", "importScripts", "navigator", "Worker", "host", "clr", "xHost"];

    private static readonly string[] remotePaths =
    [
        "https://example.invalid/x.js",
        "http://example.invalid/x",
        "file://server/share/x.js",
        @"\\server\share\x.js",
        "//server/share/x.js",
        @"\\?\UNC\server\share\x.js",
        @"@cscratch/\\server\share\x",
        "@cscratch///server/share/x"
    ];

    private static readonly bool[] scriptKinds = [true, false];

    private readonly ScriptTestEnvironment environment = new();

    public static TheoryData<string, bool> NetworkGlobalCases => CrossWithScriptKinds(networkGlobals);

    public static TheoryData<string, bool> RemotePathCases => CrossWithScriptKinds(remotePaths);

    public void Dispose()
    {
        environment.Dispose();
    }

    [Theory]
    [MemberData(nameof(NetworkGlobalCases))]
    public async Task Global_NetworkCapable_IsUndefined(string name, bool builtIn)
    {
        string result = await RunAsync(builtIn, "function main(s) { s.text = typeof " + name + "; }");

        Assert.Equal(Undefined, result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Globals_NoneLooksNetworkCapable(bool builtIn)
    {
        string body = "const pattern = /" + NetworkGlobalPattern + "/i;\n"
            + "function main(s) { s.text = Object.getOwnPropertyNames(globalThis).filter(name => pattern.test(name)).join(','); }";

        string result = await RunAsync(builtIn, body);

        Assert.Equal(string.Empty, result);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DynamicImport_RemoteModule_Rejects(bool builtIn)
    {
        string body = "let outcome = 'pending';\n"
            + "try { import('https://example.invalid/x.js').then(() => { outcome = 'loaded'; }, error => { outcome = 'rejected: ' + error; }); }\n"
            + "catch (error) { outcome = 'rejected: ' + error; }\n"
            + "function main(s) { s.text = outcome; }";

        string result = await RunAsync(builtIn, body);

        Assert.StartsWith(RejectedPrefix, result, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(RemotePathCases))]
    public async Task Require_RemoteOrNetworkPath_ReturnsUndefined(string path, bool builtIn)
    {
        string literal = path.Replace(@"\", @"\\", StringComparison.Ordinal);

        string result = await RunAsync(builtIn, "const m = require('" + literal + "');\nfunction main(s) { s.text = typeof m; }");

        Assert.Equal(Undefined, result);
    }

    // A UNC candidate would make File.Exists open an SMB connection, so resolution itself must stay on local folders.
    [Theory]
    [MemberData(nameof(RemotePathCases))]
    public void Resolve_RemoteOrNetworkPath_NeverLeavesLocalFolders(string path, bool builtIn)
    {
        ScriptModuleLoader loader = new(environment.BuiltInFolder);
        string folder = builtIn ? environment.BuiltInFolder : environment.UserFolder;
        Script script = new(new ScriptMetadata(ScriptName, null, null, null, null, NoBias), string.Empty, Path.Combine(folder, ScriptFileName), builtIn);

        string? resolved = loader.Resolve(script, path);

        Assert.True(resolved is null || IsLocalUnder(resolved, environment.Root), resolved);
    }

    private static TheoryData<string, bool> CrossWithScriptKinds(string[] values)
    {
        TheoryData<string, bool> cases = new();
        foreach (string value in values)
        {
            foreach (bool builtIn in scriptKinds)
            {
                cases.Add(value, builtIn);
            }
        }

        return cases;
    }

    private static bool IsLocalUnder(string path, string folder)
    {
        string root = Path.EndsInDirectorySeparator(folder) ? folder : folder + Path.DirectorySeparatorChar;
        return !path.StartsWith(UncPrefix, StringComparison.Ordinal) && path.StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<string> RunAsync(bool builtIn, string body)
    {
        string folder = builtIn ? environment.BuiltInFolder : environment.UserFolder;
        ScriptTestEnvironment.WriteFile(folder, ScriptFileName, ScriptTestEnvironment.Source(ScriptName, body));
        ScriptTestHost host = environment.CreateHost();
        await host.Manager.LoadAsync();
        host.ClearMessages();

        string result = await host.RunOnTextAsync(ScriptName, InputText);

        Assert.Empty(host.Messages);
        return result;
    }
}
