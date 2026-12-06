using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace cScratch.Tests.Privacy;

/// <summary>Lists network-capable references in an assembly's metadata without loading the assembly.</summary>
internal static class PrivacyMetadataScanner
{
    public const string AssemblyReferenceFinding = " references assembly ";
    public const string TypeReferenceFinding = " references type ";
    public const string MemberReferenceFinding = " calls ";

    private const string NamespaceSeparator = ".";
    private const string NestedTypeSeparator = "+";
    private const string WebViewPrefix = "Microsoft.Web.WebView2";

    private static readonly HashSet<string> forbiddenAssemblies = new(StringComparer.OrdinalIgnoreCase)
    {
        "System.Net.Http",
        "System.Net.HttpListener",
        "System.Net.Mail",
        "System.Net.NameResolution",
        "System.Net.Ping",
        "System.Net.Quic",
        "System.Net.Requests",
        "System.Net.Security",
        "System.Net.Sockets",
        "System.Net.WebClient",
        "System.Net.WebSockets",
        "System.Net.WebSockets.Client"
    };

    // Windows.Networking covers BackgroundDownloader; Windows.Security.Authentication covers WebAuthenticationBroker.
    private static readonly string[] forbiddenNamespaces =
    [
        "System.Net.Http",
        "System.Net.Mail",
        "System.Net.NetworkInformation",
        "System.Net.Quic",
        "System.Net.Sockets",
        "System.Net.WebSockets",
        "Windows.Networking",
        "Windows.Web",
        "Windows.Security.Authentication",
        "Microsoft.Security.Authentication.OAuth",
        "Windows.ApplicationModel.Store",
        "Windows.Services.Store",
        "Windows.Services.Maps",
        "Windows.Management.Deployment",
        "Microsoft.Windows.Management.Deployment",
        "Windows.System.RemoteSystems",
        "Windows.Media.Playback",
        "Windows.ApplicationModel.Background",
        "Microsoft.Windows.ApplicationModel.Background",
        "Microsoft.Windows.PushNotifications",
        WebViewPrefix
    ];

    private static readonly HashSet<string> forbiddenTypes = new(StringComparer.Ordinal)
    {
        "System.Net.Dns",
        "System.Net.FtpWebRequest",
        "System.Net.HttpListener",
        "System.Net.HttpWebRequest",
        "System.Net.WebClient",
        "System.Net.WebRequest",
        "System.Xml.XmlUrlResolver",
        "Microsoft.Windows.ApplicationModel.WindowsAppRuntime.DeploymentManager",
        "Microsoft.UI.Xaml.Controls.WebView2",
        "Microsoft.UI.Xaml.Controls.MapControl",
        "Microsoft.UI.Xaml.Controls.MapElement",
        "Microsoft.UI.Xaml.Controls.MapElementsLayer",
        "Microsoft.UI.Xaml.Controls.MapIcon",
        "Microsoft.UI.Xaml.Controls.MapLayer",
        "Microsoft.UI.Xaml.Controls.MediaPlayerElement"
    };

    // Launching a URI or file, or shell-executing a process, can open a browser; the others fetch from a URI or activate COM by name.
    private static readonly (string TypeName, string MemberPrefix)[] forbiddenMembers =
    [
        ("Windows.System.Launcher", "LaunchUri"),
        ("Windows.System.Launcher", "LaunchFile"),
        ("System.Diagnostics.Process", "Start"),
        ("Windows.Media.Core.MediaSource", "CreateFromUri"),
        ("Windows.Storage.StorageFile", "CreateStreamedFileFromUri"),
        ("Windows.Storage.StorageFile", "ReplaceWithStreamedFileFromUri"),
        ("System.Type", "GetTypeFromProgID"),
        ("System.Type", "GetTypeFromCLSID"),
        ("System.Runtime.InteropServices.Marshal", "BindToMoniker")
    ];

    public static IReadOnlyList<string> Scan(string assemblyPath)
    {
        using (FileStream stream = File.OpenRead(assemblyPath))
        {
            using (PEReader portableExecutable = new(stream))
            {
                MetadataReader reader = portableExecutable.GetMetadataReader();
                string assemblyName = Path.GetFileName(assemblyPath);
                List<string> findings = [];
                AddAssemblyReferences(reader, assemblyName, findings);
                AddTypeReferences(reader, assemblyName, findings);
                AddMemberReferences(reader, assemblyName, findings);
                return findings;
            }
        }
    }

    private static void AddAssemblyReferences(MetadataReader reader, string assemblyName, List<string> findings)
    {
        foreach (AssemblyReferenceHandle handle in reader.AssemblyReferences)
        {
            string name = reader.GetString(reader.GetAssemblyReference(handle).Name);
            if (forbiddenAssemblies.Contains(name) || name.StartsWith(WebViewPrefix, StringComparison.OrdinalIgnoreCase))
            {
                findings.Add(assemblyName + AssemblyReferenceFinding + name);
            }
        }
    }

    private static void AddTypeReferences(MetadataReader reader, string assemblyName, List<string> findings)
    {
        foreach (TypeReferenceHandle handle in reader.TypeReferences)
        {
            string typeName = GetFullName(reader, handle);
            if (forbiddenTypes.Contains(typeName) || forbiddenNamespaces.Any(name => IsInNamespace(typeName, name)))
            {
                findings.Add(assemblyName + TypeReferenceFinding + typeName);
            }
        }
    }

    private static void AddMemberReferences(MetadataReader reader, string assemblyName, List<string> findings)
    {
        foreach (MemberReferenceHandle handle in reader.MemberReferences)
        {
            MemberReference member = reader.GetMemberReference(handle);
            if (member.Parent.Kind != HandleKind.TypeReference)
            {
                continue;
            }

            string typeName = GetFullName(reader, (TypeReferenceHandle)member.Parent);
            string memberName = reader.GetString(member.Name);
            if (forbiddenMembers.Any(forbidden => forbidden.TypeName == typeName && memberName.StartsWith(forbidden.MemberPrefix, StringComparison.Ordinal)))
            {
                findings.Add(assemblyName + MemberReferenceFinding + typeName + NamespaceSeparator + memberName);
            }
        }
    }

    private static bool IsInNamespace(string typeName, string namespaceName)
    {
        return typeName.StartsWith(namespaceName + NamespaceSeparator, StringComparison.Ordinal);
    }

    private static string GetFullName(MetadataReader reader, TypeReferenceHandle handle)
    {
        TypeReference type = reader.GetTypeReference(handle);
        string name = reader.GetString(type.Name);
        if (type.ResolutionScope.Kind == HandleKind.TypeReference)
        {
            return GetFullName(reader, (TypeReferenceHandle)type.ResolutionScope) + NestedTypeSeparator + name;
        }

        string namespaceName = reader.GetString(type.Namespace);
        return namespaceName.Length == 0 ? name : namespaceName + NamespaceSeparator + name;
    }
}
