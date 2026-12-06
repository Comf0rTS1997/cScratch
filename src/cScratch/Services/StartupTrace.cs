using System.Diagnostics;
using System.Text;

namespace cScratch.Services;

/// <summary>While diagnostic logs are switched on, writes one line per launch phase to startup.log, straight through to disk, so a crash that no managed handler sees still leaves the last phase reached; otherwise it does nothing and creates no file.</summary>
public sealed class StartupTrace
{
    private const string FileName = "startup.log";
    private const string RolledFileName = "startup.1.log";
    private const int BufferSize = 4096;

    private readonly string folder;
    private readonly bool isEnabled;
    private readonly object gate = new();
    private readonly Stopwatch clock = Stopwatch.StartNew();

    public StartupTrace(string folder, bool isEnabled)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        this.folder = folder;
        this.isEnabled = isEnabled;
        if (isEnabled)
        {
            KeepPreviousLaunch();
        }
    }

    public string FilePath => Path.Combine(folder, FileName);

    /// <summary>Notes that a launch phase was reached.</summary>
    public void Mark(string phase)
    {
        ArgumentNullException.ThrowIfNull(phase);
        Append(phase);
    }

    /// <summary>Notes a problem seen during launch, with whatever detail the caller has.</summary>
    public void Record(string title, string detail)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(detail);
        Append($"{title}{Environment.NewLine}{detail}");
    }

    private void KeepPreviousLaunch()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                File.Move(FilePath, Path.Combine(folder, RolledFileName), true);
            }
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // A stale file only means this launch's lines are appended to the old ones.
            Debug.WriteLine($"Could not keep the previous {FileName}: {failure}");
        }
    }

    private void Append(string text)
    {
        if (!isEnabled)
        {
            return;
        }

        byte[] bytes = Encoding.UTF8.GetBytes($"{clock.ElapsedMilliseconds,7} ms  {text}{Environment.NewLine}");
        lock (gate)
        {
            try
            {
                Directory.CreateDirectory(folder);
                using FileStream stream = new(FilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite, BufferSize, FileOptions.WriteThrough);
                stream.Write(bytes);
                stream.Flush(true);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                // Nothing else can report a failed trace write, so the debugger trace is the last place left.
                Debug.WriteLine($"Could not write {FilePath}: {failure}");
            }
        }
    }
}
