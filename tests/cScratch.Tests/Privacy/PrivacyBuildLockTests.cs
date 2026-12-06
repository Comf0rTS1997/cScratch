using System.Text.Json;

namespace cScratch.Tests.Privacy;

/// <summary>Locks in the build settings docs/privacy.md relies on: no Bootstrap or Deployment Manager initializer, and the three runtime switches.</summary>
public sealed class PrivacyBuildLockTests
{
    private const string RuntimeConfigFileName = "cScratch.runtimeconfig.json";
    private const string RuntimeOptionsProperty = "runtimeOptions";
    private const string ConfigPropertiesProperty = "configProperties";
    private const string SelfContainedInitializer = "UndockedRegFreeWinRTCS.AutoInitialize";
    private const string InitializerFinding = "compiles in the initializer ";
    private const string SwitchFinding = " must be false in ";

    private static readonly string[] forbiddenInitializers = ["BootstrapCS", "DeploymentManagerCS"];

    private static readonly string[] disabledSwitches =
    [
        "System.Diagnostics.Tracing.EventSource.IsSupported",
        "System.Net.Http.EnableActivityPropagation",
        "System.Xml.XmlResolver.IsNetworkingEnabledByDefault"
    ];

    [PrivacyArtifactFact(PrivacyArtifact.AppBuild)]
    public void AppAssembly_HasNoBootstrapOrDeploymentManagerInitializer()
    {
        PrivacyAssert.NoFindings(PrivacyAuditTargets.Audit(PrivacyAuditTargets.AppAssemblies, FindForbiddenInitializers));
    }

    // Guards the test above against a scan that silently finds no initializers at all.
    [PrivacyArtifactFact(PrivacyArtifact.AppBuild)]
    public void AppAssembly_HasSelfContainedInitializer()
    {
        foreach (string path in PrivacyAuditTargets.AppAssemblies)
        {
            Assert.Contains(PrivacyIlScanner.ScanTypeDefinitions(path), type => type.Contains(SelfContainedInitializer, StringComparison.Ordinal));
        }
    }

    [PrivacyArtifactFact(PrivacyArtifact.AppBuild)]
    public void RuntimeConfig_DisablesEventSourceActivityPropagationAndXmlNetworking()
    {
        PrivacyAssert.NoFindings(PrivacyAuditTargets.AppAssemblies.SelectMany(FindEnabledSwitches).ToList());
    }

    private static IEnumerable<string> FindForbiddenInitializers(string assemblyPath)
    {
        return PrivacyIlScanner.ScanTypeDefinitions(assemblyPath)
            .Where(type => forbiddenInitializers.Any(name => type.Contains(name, StringComparison.Ordinal)))
            .Select(type => InitializerFinding + type);
    }

    private static IEnumerable<string> FindEnabledSwitches(string assemblyPath)
    {
        string configPath = Path.Combine(Path.GetDirectoryName(assemblyPath)!, RuntimeConfigFileName);
        using (JsonDocument config = JsonDocument.Parse(File.ReadAllText(configPath)))
        {
            JsonElement properties = config.RootElement.GetProperty(RuntimeOptionsProperty).GetProperty(ConfigPropertiesProperty);
            return disabledSwitches
                .Where(name => !properties.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.False)
                .Select(name => name + SwitchFinding + PrivacyRepository.Relative(configPath))
                .ToList();
        }
    }
}
