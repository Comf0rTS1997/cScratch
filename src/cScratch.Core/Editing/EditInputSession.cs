namespace cScratch.Core.Editing;

/// <summary>Turns the text a hidden input sink gains into document edits: plain typing, and an IME composition that the document shows while it lasts.</summary>
public sealed class EditInputSession
{
    private string sinkText = string.Empty;
    private string baseText = string.Empty;
    private string compositionText = string.Empty;
    private int compositionStart;
    private int coveredLength;

    public bool IsComposing { get; private set; }

    /// <summary>The document range that holds the composition text, or null while it holds none.</summary>
    public EditSelection? CompositionRange => IsComposing && compositionText.Length > 0 ? new EditSelection(compositionStart, compositionText.Length) : null;

    /// <summary>True when the sink keeps text nobody needs any more, so it should be emptied; never during a composition, which would break it.</summary>
    public bool IsSinkDirty => !IsComposing && sinkText.Length > 0;

    /// <summary>The sink text changed: types the text it gained at the selection, or updates the composition when one is under way.</summary>
    public EditInputEdit? OnTextChanged(string newSinkText, EditSelection selection)
    {
        ArgumentNullException.ThrowIfNull(newSinkText);
        if (IsComposing)
        {
            return UpdateComposition(newSinkText);
        }

        string inserted = ReadInserted(sinkText, newSinkText);
        sinkText = newSinkText;
        return inserted.Length == 0 ? null : new EditInputEdit(selection.Start, selection.Length, inserted);
    }

    /// <summary>An IME starts composing; its text replaces the selection as soon as there is any.</summary>
    public void BeginComposition(EditSelection selection)
    {
        IsComposing = true;
        baseText = sinkText;
        compositionText = string.Empty;
        compositionStart = selection.Start;
        coveredLength = selection.Length;
    }

    /// <summary>The composition ended with the given sink text: commits what it holds, which is nothing for a cancelled one.</summary>
    public EditInputEdit? EndComposition(string finalSinkText)
    {
        ArgumentNullException.ThrowIfNull(finalSinkText);
        if (!IsComposing)
        {
            return null;
        }

        EditInputEdit? edit = UpdateComposition(finalSinkText);
        Stop(finalSinkText);
        return edit;
    }

    /// <summary>Forgets a composition without an edit, for when it can no longer be applied; the text it showed stays in the document.</summary>
    public void Reset(string currentSinkText)
    {
        ArgumentNullException.ThrowIfNull(currentSinkText);
        Stop(currentSinkText);
    }

    /// <summary>False when the selection left the composition, which can then no longer go on where it began.</summary>
    public bool KeepsComposition(EditSelection selection)
    {
        return !IsComposing || (selection.Start >= compositionStart && selection.End <= compositionStart + coveredLength);
    }

    private static string ReadInserted(string before, string after)
    {
        EditTextChange change = EditTextDiff.Compute(before, after);
        return after.Substring(change.Start, change.NewLength);
    }

    private EditInputEdit? UpdateComposition(string newSinkText)
    {
        string text = ReadInserted(baseText, newSinkText);
        if (text == compositionText)
        {
            return null;
        }

        EditInputEdit edit = new(compositionStart, coveredLength, text);
        compositionText = text;
        coveredLength = text.Length;
        return edit;
    }

    private void Stop(string currentSinkText)
    {
        IsComposing = false;
        sinkText = currentSinkText;
        baseText = string.Empty;
        compositionText = string.Empty;
        coveredLength = 0;
    }
}
