namespace cScratch.Tests.Privacy;

/// <summary>Every framework and Windows API through which our code could put data on disk or in the registry.</summary>
internal static class PrivacyWriteSinks
{
    private const string Constructor = ".ctor";
    private const string Setter = "set_";
    private const string AnyMember = "";

    private static readonly string[] none = [];
    private static readonly string[] readOnlyOpeners = ["OpenRead", "OpenText"];

    // A FileStream opened by path counts whatever its FileAccess, because access is a runtime value; read with File.OpenRead instead.
    public static IReadOnlyList<PrivacyWriteSink> All { get; } =
    [
        new("System.IO.File", ["Write", "Append", "Create", "Move", "Copy", "Replace", "Delete", "Open", "Set", "Encrypt", "Decrypt"], readOnlyOpeners, false),
        new("System.IO.FileInfo", ["MoveTo", "CopyTo", "Delete", "Create", "AppendText", "Open", "Replace", "Encrypt", "Decrypt", Setter], readOnlyOpeners, false),
        new("System.IO.FileSystemInfo", ["Delete", "CreateAsSymbolicLink", Setter], none, false),
        new("System.IO.DirectoryInfo", ["Create", "Delete", "MoveTo", Setter], none, false),
        new("System.IO.Directory", ["Create", "Delete", "Move", "Set"], none, false),
        new("System.IO.Path", ["GetTempFileName", "GetTempPath"], none, false),
        new("System.IO.FileStream", [Constructor], none, true),
        new("System.IO.StreamWriter", [Constructor], none, true),
        new("System.IO.RandomAccess", ["Write", "SetLength"], none, false),
        new("System.IO.MemoryMappedFiles.MemoryMappedFile", ["CreateFromFile"], none, false),
        new("System.IO.Compression.ZipFile", ["Create", "Extract", "Open"], ["OpenRead"], false),
        new("System.IO.Compression.ZipFileExtensions", ["ExtractTo"], none, false),
        new("System.IO.IsolatedStorage.IsolatedStorageFile", [AnyMember], none, false),
        new("System.IO.IsolatedStorage.IsolatedStorageFileStream", [Constructor], none, false),
        new("System.Xml.Linq.XDocument", ["Save"], none, true),
        new("System.Xml.Linq.XElement", ["Save"], none, true),
        new("System.Xml.XmlDocument", ["Save"], none, true),
        new("System.Xml.XmlWriter", ["Create"], none, true),
        new("Microsoft.Win32.Registry", ["SetValue"], none, false),
        new("Microsoft.Win32.RegistryKey", ["SetValue", "CreateSubKey", "DeleteValue", "DeleteSubKey"], none, false),
        new("Windows.Storage.FileIO", ["Write", "Append"], none, false),
        new("Windows.Storage.PathIO", ["Write", "Append"], none, false),
        new("Windows.Storage.StorageFile", ["CreateStreamedFile", "ReplaceWithStreamedFile", "Copy", "Move", "Rename", "Delete", "OpenAsync", "OpenTransactedWrite"], none, false),
        new("Windows.Storage.IStorageFile", ["Copy", "Move", "OpenAsync", "OpenTransactedWrite"], none, false),
        new("Windows.Storage.IStorageItem", ["Rename", "Delete"], none, false),
        new("Windows.Storage.StorageFolder", ["Create", "Rename", "Delete"], none, false),
        new("Windows.Storage.IStorageFolder", ["Create"], none, false),
        new("Windows.Storage.Streams.FileRandomAccessStream", ["Open"], none, false),
        new("Windows.Storage.CachedFileManager", [AnyMember], none, false),
        new("Windows.Storage.DownloadsFolder", [AnyMember], none, false),
        new("Windows.Storage.ApplicationData", [AnyMember], none, false),
        new("Microsoft.Windows.Storage.ApplicationData", [AnyMember], none, false)
    ];

    public static bool IsSink(PrivacyIlCall call)
    {
        return All.Any(sink => sink.Matches(call));
    }
}
