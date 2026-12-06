using cScratch.Core.Scripting;

namespace cScratch.Core.Editing;

/// <summary>Validated script replacements with normalized line breaks and the selection to show afterwards.</summary>
public sealed class EditReplacementPlan
{
    private EditReplacementPlan(IReadOnlyList<ScriptReplacement> replacements, EditSelection selectionAfter)
    {
        Replacements = replacements;
        SelectionAfter = selectionAfter;
    }

    /// <summary>Ascending, non-overlapping replacements whose NewText uses '\n' line breaks.</summary>
    public IReadOnlyList<ScriptReplacement> Replacements { get; }

    public EditSelection SelectionAfter { get; }

    /// <summary>Plans the edit; selections are the spans the script ran on and caretIndex is the caret at capture time.</summary>
    public static EditReplacementPlan Create(
        int textLength,
        int caretIndex,
        IReadOnlyList<EditSelection> selections,
        IReadOnlyList<ScriptReplacement> replacements)
    {
        ArgumentNullException.ThrowIfNull(selections);
        ArgumentNullException.ThrowIfNull(replacements);
        ArgumentOutOfRangeException.ThrowIfNegative(textLength);
        Validate(textLength, replacements);
        ScriptReplacement[] normalized = replacements
            .Select(replacement => replacement with { NewText = EditLineBreaks.Normalize(replacement.NewText) })
            .ToArray();
        return new EditReplacementPlan(normalized, ResolveSelection(textLength, caretIndex, selections, normalized));
    }

    private static void Validate(int textLength, IReadOnlyList<ScriptReplacement> replacements)
    {
        int previousEnd = 0;
        foreach (ScriptReplacement replacement in replacements)
        {
            ArgumentNullException.ThrowIfNull(replacement, nameof(replacements));
            ArgumentNullException.ThrowIfNull(replacement.NewText, nameof(replacements));
            ScriptTextSpan span = replacement.Span;
            if (span.Start < previousEnd || span.Length < 0 || span.End > textLength)
            {
                throw new ArgumentException(
                    $"Replacement span {span} must be ascending, non-overlapping and within text length {textLength}.",
                    nameof(replacements));
            }

            previousEnd = span.End;
        }
    }

    private static EditSelection ResolveSelection(
        int textLength,
        int caretIndex,
        IReadOnlyList<EditSelection> selections,
        IReadOnlyList<ScriptReplacement> replacements)
    {
        if (replacements.Count == 0)
        {
            return EditSelection.Caret(Math.Clamp(caretIndex, 0, textLength));
        }

        int newLength = textLength + replacements.Sum(replacement => replacement.NewText.Length - replacement.Span.Length);
        if (replacements.Count == 1)
        {
            ScriptReplacement only = replacements[0];
            EditSelection replaced = new(only.Span.Start, only.Span.Length);
            if (!replaced.IsEmpty && selections.Contains(replaced))
            {
                return new EditSelection(only.Span.Start, only.NewText.Length);
            }

            if (only.Span.Start == 0 && only.Span.Length == textLength)
            {
                return EditSelection.Caret(Math.Clamp(caretIndex, 0, newLength));
            }
        }

        return EditSelection.Caret(GetLastReplacementEnd(replacements));
    }

    private static int GetLastReplacementEnd(IReadOnlyList<ScriptReplacement> replacements)
    {
        int shift = 0;
        for (int index = 0; index < replacements.Count - 1; index++)
        {
            shift += replacements[index].NewText.Length - replacements[index].Span.Length;
        }

        ScriptReplacement last = replacements[^1];
        return last.Span.Start + shift + last.NewText.Length;
    }
}
