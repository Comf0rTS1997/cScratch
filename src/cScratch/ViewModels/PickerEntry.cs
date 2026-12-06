using cScratch.Core.Scripting;

namespace cScratch.ViewModels;

/// <summary>One picker row; scripts and native tools share it through the run delegate and their script-style metadata.</summary>
public sealed class PickerEntry
{
    private readonly Func<Task> run;

    public PickerEntry(PickerEntryKind kind, ScriptMetadata metadata, string title, string subtitle, string glyph, Func<Task> run)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(subtitle);
        ArgumentNullException.ThrowIfNull(glyph);
        ArgumentNullException.ThrowIfNull(run);
        Kind = kind;
        Metadata = metadata;
        Title = title;
        Subtitle = subtitle;
        Glyph = glyph;
        this.run = run;
    }

    public PickerEntryKind Kind { get; }

    /// <summary>What the search ranks the row by.</summary>
    public ScriptMetadata Metadata { get; }

    public string Title { get; }

    public string Subtitle { get; }

    public string Glyph { get; }

    public Task RunAsync()
    {
        return run();
    }
}
