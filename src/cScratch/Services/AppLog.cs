using System.Threading.Channels;
using cScratch.Core.Settings;

namespace cScratch.Services;

public sealed class AppLog : IAppLog
{
    public const int MaxBufferedEntries = 500;

    private const string FileName = "cScratch.log";
    private const string RolledFileName = "cScratch.1.log";
    private const string LogFilePattern = "cScratch*.log";
    private const string StartupFilePattern = "startup*.log";
    private const string DeleteFailureSource = "Delete saved logs";
    private const long MaxFileBytes = 1024 * 1024;

    private readonly string folder;
    private readonly object gate = new();
    private readonly Queue<string> buffer = new();
    private readonly Channel<LogItem> queue = Channel.CreateUnbounded<LogItem>(new UnboundedChannelOptions { SingleReader = true });
    private bool isSavingToDisk;

    public AppLog(string folder, IAppSettingsStore settingsStore, bool saveToDisk)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentNullException.ThrowIfNull(settingsStore);
        this.folder = folder;
        isSavingToDisk = saveToDisk;
        settingsStore.Saved += OnSettingsSaved;
        _ = Task.Run(WriteQueuedAsync);
    }

    public string FilePath => Path.Combine(folder, FileName);

    public void WriteFailure(string source, Exception exception)
    {
        string text = Format(source, exception);
        lock (gate)
        {
            Remember(text);
            if (isSavingToDisk)
            {
                // The queue is unbounded, so writing to it never blocks and only fails once the app is shutting down.
                queue.Writer.TryWrite(new LogItem(text, null));
            }
        }
    }

    public void WriteFailureNow(string source, Exception exception)
    {
        string text = Format(source, exception);
        lock (gate)
        {
            Remember(text);
            AppendToFile(text);
        }
    }

    public bool TryFlush(TimeSpan timeout)
    {
        lock (gate)
        {
            if (!isSavingToDisk)
            {
                return true;
            }
        }

        using ManualResetEventSlim written = new(false);
        queue.Writer.TryWrite(new LogItem(string.Empty, written));
        return written.Wait(timeout);
    }

    public void DeleteSavedLogs()
    {
        lock (gate)
        {
            if (!Directory.Exists(folder))
            {
                return;
            }

            foreach (string path in Directory.EnumerateFiles(folder, LogFilePattern).Concat(Directory.EnumerateFiles(folder, StartupFilePattern)).ToList())
            {
                File.Delete(path);
            }

            if (!Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
            }
        }
    }

    private static string Format(string source, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(exception);
        return $"{DateTimeOffset.Now:O} [{source}]{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}";
    }

    // The newest entries are kept, so a long session cannot grow the buffer without end.
    private void Remember(string text)
    {
        if (buffer.Count >= MaxBufferedEntries)
        {
            buffer.Dequeue();
        }

        buffer.Enqueue(text);
    }

    private void OnSettingsSaved(object? sender, AppSettings settings)
    {
        lock (gate)
        {
            if (settings.SaveDiagnosticLogs == isSavingToDisk)
            {
                return;
            }

            isSavingToDisk = settings.SaveDiagnosticLogs;
            if (isSavingToDisk)
            {
                WriteBufferedEntries();
                return;
            }

            DeleteSavedLogsAfterSwitchOff();
        }
    }

    // Turning saving on keeps what already happened this session, so the first report is not missing its start.
    private void WriteBufferedEntries()
    {
        foreach (string text in buffer)
        {
            AppendToFile(text);
        }
    }

    // The switch is already off by the time this runs, so a file that cannot be deleted is kept in memory instead of failing the save.
    private void DeleteSavedLogsAfterSwitchOff()
    {
        try
        {
            DeleteSavedLogs();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            Remember(Format(DeleteFailureSource, failure));
        }
    }

    private async Task WriteQueuedAsync()
    {
        await foreach (LogItem item in queue.Reader.ReadAllAsync())
        {
            if (item.Text.Length > 0)
            {
                lock (gate)
                {
                    AppendToFile(item.Text);
                }
            }

            item.Written?.Set();
        }
    }

    // Callers hold the gate. Nothing is written once the user has switched saving off, even for entries queued before.
    private void AppendToFile(string text)
    {
        if (!isSavingToDisk)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(folder);
            RollWhenFull();
            File.AppendAllText(FilePath, text);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // A failed log write is kept in memory, because nothing else can report it.
            Remember(Format(FileName, failure));
        }
    }

    private void RollWhenFull()
    {
        FileInfo file = new(FilePath);
        if (!file.Exists || file.Length < MaxFileBytes)
        {
            return;
        }

        file.MoveTo(Path.Combine(folder, RolledFileName), true);
    }

    private readonly record struct LogItem(string Text, ManualResetEventSlim? Written);
}
