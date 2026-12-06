using cScratch.Core.Scripting;
using Microsoft.ClearScript.V8;

namespace cScratch.Tests.Scripting;

/// <summary>Host objects the bridge holds must not lead script code to engine or runtime internals even if they leak.</summary>
public sealed class ScriptHostAccessTests : IDisposable
{
    private const string ScriptName = "Prober";
    private const string ScriptFileName = "prober.js";
    private const string LeakedLoaderName = "leakedLoader";
    private const string LeakedExecutionName = "leakedExecution";
    private const string ProbeHelper =
        "function probe(read) { try { return read() === undefined ? 'hidden' : 'exposed'; } catch (e) { return 'hidden'; } }\n";

    private readonly ScriptTestEnvironment environment = new();

    public void Dispose()
    {
        environment.Dispose();
    }

    [Fact]
    public void LeakedModuleLoader_ExposesNoStateOrReflection()
    {
        using ScriptEngineFactory engines = new(ScriptEngineLimits.Default);
        using V8ScriptEngine engine = CreateBridgeEngine(engines);
        engine.AddHostObject(LeakedLoaderName, CreateLoader());

        object result = engine.Evaluate(
            ProbeHelper +
            "['target=' + probe(() => leakedLoader.Target)," +
            " 'script=' + probe(() => leakedLoader.Target.script)," +
            " 'modules=' + probe(() => leakedLoader.Target.modules)," +
            " 'load=' + probe(() => leakedLoader.Target.Load)," +
            " 'engine=' + probe(() => leakedLoader.Target.engine)," +
            " 'run=' + probe(() => leakedLoader.Target.run)," +
            " 'method=' + probe(() => leakedLoader.Method)," +
            " 'type=' + probe(() => leakedLoader.Target.GetType())," +
            " 'call=' + String(leakedLoader('nope/missing'))].join()");

        Assert.Equal("target=exposed,script=hidden,modules=hidden,load=hidden,engine=hidden,run=hidden,method=hidden,type=hidden,call=null", result);
    }

    [Fact]
    public void Probe_WithTargetTypeAsAccessContext_DetectsPrivateState()
    {
        using ScriptEngineFactory engines = new(ScriptEngineLimits.Default);
        using V8ScriptEngine engine = engines.CreateEngine();
        engine.AccessContext = typeof(ScriptModuleGateway);
        engine.AddHostObject(LeakedLoaderName, CreateLoader());

        object result = engine.Evaluate(ProbeHelper + "'modules=' + probe(() => leakedLoader.Target.modules)");

        Assert.Equal("modules=exposed", result);
    }

    [Fact]
    public void LeakedExecution_ExposesOnlyItsPublicMembers()
    {
        using ScriptEngineFactory engines = new(ScriptEngineLimits.Default);
        using V8ScriptEngine engine = CreateBridgeEngine(engines);
        List<ScriptMessage> messages = [];
        engine.AddHostObject(LeakedExecutionName, new ScriptExecution(null, "full", 0, messages.Add));

        object result = engine.Evaluate(
            ProbeHelper +
            "['fullText=' + leakedExecution.FullText," +
            " 'sink=' + probe(() => leakedExecution.messageSink)," +
            " 'index=' + probe(() => leakedExecution.insertIndex)," +
            " 'offset=' + probe(() => leakedExecution.insertOffset)," +
            " 'type=' + probe(() => leakedExecution.GetType())].join()");

        Assert.Equal("fullText=full,sink=hidden,index=hidden,offset=hidden,type=hidden", result);
    }

    [Fact]
    public async Task Run_UserScript_CannotSeeLoaderOrHostObjects()
    {
        ScriptTestEnvironment.WriteFile(
            environment.UserFolder,
            ScriptFileName,
            ScriptTestEnvironment.Source(
                ScriptName,
                "function main(s) { s.text = [typeof loadModule, typeof host, typeof execution, Object.getOwnPropertyNames(require).sort().join('|')].join(); }"));
        ScriptTestHost host = environment.CreateHost();
        await host.Manager.LoadAsync();

        string result = await host.RunOnTextAsync(ScriptName, "x");

        Assert.Equal("undefined,undefined,undefined,length|name|prototype", result);
        Assert.Empty(host.Messages);
    }

    private Func<string, string?> CreateLoader()
    {
        string code = ScriptTestEnvironment.Source(ScriptName, "function main(s) {}");
        Script script = new(ScriptMetadataParser.Parse(code), code, Path.Combine(environment.UserFolder, ScriptFileName), false);
        return ScriptModuleGateway.CreateLoader(script, new ScriptModuleLoader(environment.BuiltInFolder));
    }

    // Mirrors ScriptRuntime's engine setup so a leak is probed under production access rules.
    private static V8ScriptEngine CreateBridgeEngine(ScriptEngineFactory engines)
    {
        V8ScriptEngine engine = engines.CreateEngine();
        engine.AccessContext = ScriptBridge.HostAccessContext;
        return engine;
    }
}
