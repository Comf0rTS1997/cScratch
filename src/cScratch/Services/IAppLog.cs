namespace cScratch.Services;

/// <summary>Keeps the failures that reached the user, with their full exceptions, in memory, and on disk only while the user has switched diagnostic logs on.</summary>
public interface IAppLog
{
    /// <summary>Where the log file goes while saving is on; it does not exist otherwise.</summary>
    string FilePath { get; }

    /// <summary>Keeps the failure in memory and, while saving is on, queues it for writing; returns at once, so the UI thread never waits for the disk.</summary>
    void WriteFailure(string source, Exception exception);

    /// <summary>Same as WriteFailure, but a write while saving is on is done before returning; only for crash paths, where a queued write could be lost.</summary>
    void WriteFailureNow(string source, Exception exception);

    /// <summary>Waits until everything queued so far is on disk, which is at once when saving is off; only for the moment right before the process ends.</summary>
    bool TryFlush(TimeSpan timeout);

    /// <summary>Deletes every saved log file and the logs folder when it ends up empty; throws when a file cannot be deleted.</summary>
    void DeleteSavedLogs();
}
