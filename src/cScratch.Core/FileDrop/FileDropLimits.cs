namespace cScratch.Core.FileDrop;

/// <summary>How large a dropped file can be to be inserted, so a huge one never freezes the editor.</summary>
public static class FileDropLimits
{
    /// <summary>Largest file, in mebibytes, that can be inserted, shown to the user as MB.</summary>
    public const int MaxFileMebibytes = 16;

    /// <summary>Largest file, in bytes, that can be inserted.</summary>
    public const int MaxFileBytes = MaxFileMebibytes * BytesPerMebibyte;

    /// <summary>Most characters the texts of several dropped files may add up to, which is as much as one file at the byte limit can hold.</summary>
    public const int MaxJoinedCharacters = MaxFileBytes;

    private const int BytesPerMebibyte = 1024 * 1024;
}
