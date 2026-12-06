using cScratch.Core.Diff;

namespace cScratch.Tests.Diff;

/// <summary>Option presets shared by the diff tests.</summary>
internal static class TextDiffTestOptions
{
    public static TextDiffOptions Exact { get; } = new(false, false, false, TextDiffGranularity.Character);

    public static TextDiffOptions Words { get; } = new(false, false, false, TextDiffGranularity.Word);

    public static TextDiffOptions IgnoreWhitespace { get; } = new(true, false, false, TextDiffGranularity.Character);

    public static TextDiffOptions IgnoreCase { get; } = new(false, true, false, TextDiffGranularity.Character);

    public static TextDiffOptions IgnoreLineEndings { get; } = new(false, false, true, TextDiffGranularity.Character);

    public static string KindsOf(TextDiffResult result)
    {
        return string.Concat(result.Rows.Select(row => KindLetter(row.Kind)));
    }

    public static char KindLetter(TextDiffRowKind kind)
    {
        return kind switch
        {
            TextDiffRowKind.Unchanged => 'U',
            TextDiffRowKind.Inserted => 'I',
            TextDiffRowKind.Deleted => 'D',
            TextDiffRowKind.Modified => 'M',
            TextDiffRowKind.Collapsed => 'C',
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }
}
