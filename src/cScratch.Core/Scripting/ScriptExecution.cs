namespace cScratch.Core.Scripting;

/// <summary>Editor state behind the object passed to a script's main function; ScriptBridge maps text, fullText and friends onto it.</summary>
internal sealed class ScriptExecution
{
    private readonly int? insertIndex;
    private readonly Action<ScriptMessage> messageSink;
    private int insertOffset;

    public ScriptExecution(string? selection, string fullText, int? insertIndex, Action<ScriptMessage> messageSink)
    {
        ArgumentNullException.ThrowIfNull(fullText);
        ArgumentNullException.ThrowIfNull(messageSink);

        IsSelection = selection is not null;
        Selection = selection;
        FullText = fullText;
        this.insertIndex = insertIndex;
        this.messageSink = messageSink;
    }

    public bool IsSelection { get; }

    public string? Selection { get; set; }

    public string? FullText { get; set; }

    public string? Text
    {
        get
        {
            return IsSelection ? Selection : FullText;
        }

        set
        {
            if (IsSelection)
            {
                Selection = value;
            }
            else
            {
                FullText = value;
            }
        }
    }

    public void Insert(string? value)
    {
        if (IsSelection)
        {
            Selection = value;
            return;
        }

        if (insertIndex is not int index || FullText is null || index < 0 || index > FullText.Length)
        {
            FullText = value;
            return;
        }

        string inserted = value ?? string.Empty;

        // Clamped because the script may have shortened fullText between inserts.
        int position = Math.Min(index + insertOffset, FullText.Length);
        FullText = FullText.Insert(position, inserted);
        insertOffset += inserted.Length;
    }

    public void PostInfo(string? message)
    {
        messageSink(new ScriptMessage(ScriptMessageKind.Info, message ?? string.Empty));
    }

    public void PostError(string? message)
    {
        messageSink(new ScriptMessage(ScriptMessageKind.Error, message ?? string.Empty));
    }
}
