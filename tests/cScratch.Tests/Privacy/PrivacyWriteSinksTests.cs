namespace cScratch.Tests.Privacy;

/// <summary>Guards the disk-write audit against a sink catalog that misses writes or flags reads.</summary>
public sealed class PrivacyWriteSinksTests
{
    private const string Caller = "Probe";
    private const string CallerMember = "Run";
    private const string SettingsStoreType = "cScratch.Core.Settings.AppSettingsJsonStore";

    [Theory]
    [InlineData("System.IO.File", "WriteAllText", true)]
    [InlineData("System.IO.File", "AppendAllText", true)]
    [InlineData("System.IO.File", "OpenWrite", true)]
    [InlineData("System.IO.File", "Delete", true)]
    [InlineData("System.IO.FileInfo", "MoveTo", true)]
    [InlineData("System.IO.Directory", "CreateDirectory", true)]
    [InlineData("System.IO.Path", "GetTempFileName", true)]
    [InlineData("System.IO.FileStream", ".ctor", true)]
    [InlineData("System.IO.StreamWriter", ".ctor", true)]
    [InlineData("Microsoft.Win32.RegistryKey", "SetValue", true)]
    [InlineData("Windows.Storage.FileIO", "WriteBytesAsync", true)]
    [InlineData("Windows.Storage.StorageFile", "CreateStreamedFileAsync", true)]
    [InlineData("Windows.Storage.CachedFileManager", "DeferUpdates", true)]
    [InlineData("System.IO.File", "ReadAllText", false)]
    [InlineData("System.IO.File", "OpenRead", false)]
    [InlineData("System.IO.File", "Exists", false)]
    [InlineData("System.IO.Directory", "EnumerateFiles", false)]
    [InlineData("Windows.Storage.StorageFile", "OpenReadAsync", false)]
    [InlineData("Windows.Storage.Streams.InMemoryRandomAccessStream", "WriteAsync", false)]
    public void IsSink_PathTakingMember_MatchesOnlyWrites(string type, string member, bool expected)
    {
        Assert.Equal(expected, PrivacyWriteSinks.IsSink(new PrivacyIlCall(Caller, CallerMember, type, member, true)));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(null, true)]
    [InlineData(false, false)]
    public void IsSink_StreamWriterConstructor_CountsOnlyWhenItMayTakeAPath(bool? firstParameterIsString, bool expected)
    {
        PrivacyIlCall call = new(Caller, CallerMember, "System.IO.StreamWriter", ".ctor", firstParameterIsString);

        Assert.Equal(expected, PrivacyWriteSinks.IsSink(call));
    }

    [Fact]
    public void ScanCalls_CoreAssembly_FindsTheSettingsStoreWrite()
    {
        IReadOnlyList<PrivacyIlCall> calls = PrivacyIlScanner.ScanCalls(PrivacyAuditTargets.CoreAssembly);

        Assert.Contains(calls, call => call.CallerType == SettingsStoreType && PrivacyWriteSinks.IsSink(call));
    }
}
