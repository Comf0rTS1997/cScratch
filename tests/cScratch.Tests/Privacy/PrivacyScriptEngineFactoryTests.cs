using cScratch.Core.Scripting;
using Microsoft.ClearScript;
using Microsoft.ClearScript.JavaScript;
using Microsoft.ClearScript.V8;

namespace cScratch.Tests.Privacy;

public sealed class PrivacyScriptEngineFactoryTests
{
    private const string ModuleDocumentName = "probe.mjs";
    private const string RemoteImportSource = "import probe from 'https://example.invalid/probe.js';";

    [Fact]
    public void EngineFlags_LeaveOutDebuggingAndDynamicImports()
    {
        Assert.Equal(V8ScriptEngineFlags.None, ScriptEngineFactory.EngineFlags & ScriptEngineFactory.DebuggingEngineFlags);
        Assert.False(ScriptEngineFactory.EngineFlags.HasFlag(V8ScriptEngineFlags.EnableDynamicModuleImports));
        Assert.Equal(V8RuntimeFlags.None, ScriptEngineFactory.RuntimeFlags & ScriptEngineFactory.DebuggingRuntimeFlags);
    }

    [Fact]
    public void CreateEngine_DisablesDocumentLoading()
    {
        using (ScriptEngineFactory factory = new(ScriptEngineLimits.Default))
        {
            using (V8ScriptEngine engine = factory.CreateEngine())
            {
                Assert.Equal(DocumentAccessFlags.None, engine.DocumentSettings.AccessFlags);
            }
        }
    }

    [Fact]
    public void CreateEngine_StaticImportFromWeb_IsRefused()
    {
        using (ScriptEngineFactory factory = new(ScriptEngineLimits.Default))
        {
            using (V8ScriptEngine engine = factory.CreateEngine())
            {
                DocumentInfo module = new(ModuleDocumentName) { Category = ModuleCategory.Standard };

                Assert.ThrowsAny<ScriptEngineException>(() => engine.Execute(module, RemoteImportSource));
            }
        }
    }
}
