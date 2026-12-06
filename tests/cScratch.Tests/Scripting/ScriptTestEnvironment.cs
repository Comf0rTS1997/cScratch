namespace cScratch.Tests.Scripting;

/// <summary>Throwaway built-in and user script folders under the temp directory.</summary>
internal sealed class ScriptTestEnvironment : IDisposable
{
    private const string TempDirectoryPrefix = "cScratch.Tests.Scripting.";
    private const string BuiltInFolderName = "builtin";
    private const string LibraryFolderName = "lib";
    private const string UserFolderName = "user";

    public ScriptTestEnvironment()
    {
        Root = Path.Combine(Path.GetTempPath(), TempDirectoryPrefix + Guid.NewGuid().ToString("N"));
        BuiltInFolder = Path.Combine(Root, BuiltInFolderName);
        LibraryFolder = Path.Combine(BuiltInFolder, LibraryFolderName);
        UserFolder = Path.Combine(Root, UserFolderName);
        Directory.CreateDirectory(LibraryFolder);
        Directory.CreateDirectory(UserFolder);
    }

    public string Root { get; }

    public string BuiltInFolder { get; }

    public string LibraryFolder { get; }

    public string UserFolder { get; }

    public static string Source(string name, string body)
    {
        return "/**\n{\n  \"api\": 1,\n  \"name\": \"" + name + "\",\n}\n**/\n" + body;
    }

    public static string WriteFile(string folder, string relativePath, string content)
    {
        string path = Path.Combine(folder, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    public void CopyBuiltInLibrary(string fileName)
    {
        File.Copy(Path.Combine(ScriptTestPaths.LibraryFolder, fileName), Path.Combine(LibraryFolder, fileName));
    }

    public ScriptTestHost CreateHost()
    {
        return new ScriptTestHost(BuiltInFolder, UserFolder, ScriptTestHost.DefaultTimeout);
    }

    public ScriptTestHost CreateHost(TimeSpan timeout)
    {
        return new ScriptTestHost(BuiltInFolder, UserFolder, timeout);
    }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, true);
        }
    }
}
