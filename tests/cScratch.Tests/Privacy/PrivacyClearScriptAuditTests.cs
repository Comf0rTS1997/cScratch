namespace cScratch.Tests.Privacy;

/// <summary>Our code may use only the ClearScript members it needs today; everything that loads documents, exposes host types, debugs, profiles or writes snapshots stays out.</summary>
public sealed class PrivacyClearScriptAuditTests
{
    private const string AllowlistKind = "ClearScript";
    private const string ClearScriptNamespace = "Microsoft.ClearScript";
    private const string NamespaceSeparator = ".";
    private const string FactoryType = "cScratch.Core.Scripting.ScriptEngineFactory";
    private const string UnallowedFinding = "uses ClearScript member outside the allowlist: ";
    private const string FactoryOnlyFinding = "configures the engine outside ScriptEngineFactory: ";

    // Flags, limits and document access are fixed in ScriptEngineFactory, whose constants PrivacyScriptEngineFactoryTests pins.
    private static readonly HashSet<string> factoryOnlyMembers = new(StringComparer.Ordinal)
    {
        "Microsoft.ClearScript.V8.V8Runtime..ctor",
        "Microsoft.ClearScript.V8.V8Runtime.CreateScriptEngine",
        "Microsoft.ClearScript.V8.V8Runtime.set_MaxHeapSize",
        "Microsoft.ClearScript.V8.V8Runtime.set_MaxStackUsage",
        "Microsoft.ClearScript.V8.V8Runtime.CollectGarbage",
        "Microsoft.ClearScript.V8.V8Runtime.Dispose",
        "Microsoft.ClearScript.V8.V8RuntimeConstraints..ctor",
        "Microsoft.ClearScript.V8.V8RuntimeConstraints.set_MaxOldSpaceSize",
        "Microsoft.ClearScript.DocumentSettings..ctor",
        "Microsoft.ClearScript.DocumentSettings.set_AccessFlags",
        "Microsoft.ClearScript.ScriptEngine.set_DocumentSettings"
    };

    private static readonly HashSet<string> sharedMembers = new(StringComparer.Ordinal)
    {
        "Microsoft.ClearScript.ScriptEngine.Execute",
        "Microsoft.ClearScript.ScriptEngine.Evaluate",
        "Microsoft.ClearScript.ScriptEngine.set_AccessContext",
        "Microsoft.ClearScript.ScriptEngine.Interrupt",
        "Microsoft.ClearScript.ScriptEngine.Dispose",
        "Microsoft.ClearScript.DocumentInfo..ctor",
        "Microsoft.ClearScript.DocumentInfo.set_Flags",
        "Microsoft.ClearScript.ScriptObject.Invoke",
        "Microsoft.ClearScript.ScriptObject.Dispose",
        "Microsoft.ClearScript.IScriptEngineException.get_Message",
        "Microsoft.ClearScript.IScriptEngineException.get_IsFatal"
    };

    [Fact]
    public void CoreAssembly_UsesOnlyAllowedClearScriptMembers()
    {
        PrivacyAssert.NoFindings(PrivacyAuditTargets.Audit([PrivacyAuditTargets.CoreAssembly], FindUnallowedUses));
    }

    [PrivacyArtifactFact(PrivacyArtifact.AppBuild)]
    public void AppAssembly_UsesOnlyAllowedClearScriptMembers()
    {
        PrivacyAssert.NoFindings(PrivacyAuditTargets.Audit(PrivacyAuditTargets.AppAssemblies, FindUnallowedUses));
    }

    [PrivacyArtifactFact(PrivacyArtifact.AppBuild)]
    public void Allowlist_HasNoStaleEntries()
    {
        IEnumerable<string> used = PrivacyAuditTargets.All.SelectMany(PrivacyIlScanner.ScanCalls).Where(IsClearScript).Select(Key);

        PrivacyAssert.NoFindings(PrivacyAuditTargets.FindStaleEntries(factoryOnlyMembers.Concat(sharedMembers), used, AllowlistKind));
    }

    private static IEnumerable<string> FindUnallowedUses(string assemblyPath)
    {
        List<string> findings = [];
        foreach (PrivacyIlCall call in PrivacyIlScanner.ScanCalls(assemblyPath).Where(IsClearScript))
        {
            string key = Key(call);
            if (factoryOnlyMembers.Contains(key) && call.CallerType != FactoryType)
            {
                findings.Add(FactoryOnlyFinding + call.Describe());
            }
            else if (!factoryOnlyMembers.Contains(key) && !sharedMembers.Contains(key))
            {
                findings.Add(UnallowedFinding + call.Describe());
            }
        }

        return findings.Distinct(StringComparer.Ordinal);
    }

    private static bool IsClearScript(PrivacyIlCall call)
    {
        return call.TargetType.StartsWith(ClearScriptNamespace + NamespaceSeparator, StringComparison.Ordinal);
    }

    private static string Key(PrivacyIlCall call)
    {
        return call.TargetType + NamespaceSeparator + call.TargetMember;
    }
}
