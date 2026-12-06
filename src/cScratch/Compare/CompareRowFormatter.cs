using System.Globalization;
using cScratch.Core.Diff;
using Microsoft.UI.Xaml;

namespace cScratch.Compare;

/// <summary>Pure x:Bind helpers that turn a diff row into display text, screen reader names and per-kind layer visibility.</summary>
public static class CompareRowFormatter
{
    /// <summary>Longer lines are cut so a single huge line cannot stall text layout.</summary>
    public const int MaxDisplayedLineLength = 10_000;

    private const string TruncationMarker = "…";
    private const string CollapsedFormat = "⋯ {0:N0} unchanged lines";
    private const string SingleCollapsedText = "⋯ 1 unchanged line";
    private const string UnchangedNameFormat = "Unchanged, left line {0}, right line {1}";
    private const string InsertedNameFormat = "Inserted, right line {0}";
    private const string DeletedNameFormat = "Deleted, left line {0}";
    private const string ModifiedNameFormat = "Modified, left line {0}, right line {1}";
    private const string CollapsedNameFormat = "{0:N0} unchanged lines hidden";

    public static string DisplayText(string? text)
    {
        if (text is null)
        {
            return string.Empty;
        }

        if (text.Length <= MaxDisplayedLineLength)
        {
            return text;
        }

        // Never end on half a surrogate pair, which would render as a replacement box.
        int length = char.IsHighSurrogate(text[MaxDisplayedLineLength - 1]) ? MaxDisplayedLineLength - 1 : MaxDisplayedLineLength;
        return string.Concat(text.AsSpan(0, length), TruncationMarker);
    }

    /// <summary>Character count DisplayText produces for a line of the given length.</summary>
    public static int DisplayLength(int lineLength)
    {
        return lineLength <= MaxDisplayedLineLength ? lineLength : MaxDisplayedLineLength + TruncationMarker.Length;
    }

    public static string LineNumber(TextDiffRowKind kind, int? number)
    {
        if (kind == TextDiffRowKind.Collapsed || number is not int value)
        {
            return string.Empty;
        }

        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Screen reader name of a row, built from cheap fields so it never slices the line text.</summary>
    public static string AccessibleName(TextDiffRowKind kind, int? leftNumber, int? rightNumber, int hiddenLineCount)
    {
        return kind switch
        {
            TextDiffRowKind.Unchanged => Format(UnchangedNameFormat, leftNumber, rightNumber),
            TextDiffRowKind.Inserted => Format(InsertedNameFormat, rightNumber),
            TextDiffRowKind.Deleted => Format(DeletedNameFormat, leftNumber),
            TextDiffRowKind.Modified => Format(ModifiedNameFormat, leftNumber, rightNumber),
            TextDiffRowKind.Collapsed => string.Format(CultureInfo.CurrentCulture, CollapsedNameFormat, hiddenLineCount),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown row kind.")
        };
    }

    public static string CollapsedText(int hiddenLineCount)
    {
        return hiddenLineCount == 1
            ? SingleCollapsedText
            : string.Format(CultureInfo.CurrentCulture, CollapsedFormat, hiddenLineCount);
    }

    public static Visibility LeftChangeVisibility(TextDiffRowKind kind)
    {
        return ToVisibility(kind is TextDiffRowKind.Deleted or TextDiffRowKind.Modified);
    }

    public static Visibility RightChangeVisibility(TextDiffRowKind kind)
    {
        return ToVisibility(kind is TextDiffRowKind.Inserted or TextDiffRowKind.Modified);
    }

    /// <summary>The left side has no line when the right side gained one.</summary>
    public static Visibility LeftMissingVisibility(TextDiffRowKind kind)
    {
        return ToVisibility(kind == TextDiffRowKind.Inserted);
    }

    /// <summary>The right side has no line when the left side lost one.</summary>
    public static Visibility RightMissingVisibility(TextDiffRowKind kind)
    {
        return ToVisibility(kind == TextDiffRowKind.Deleted);
    }

    public static Visibility CollapsedVisibility(TextDiffRowKind kind)
    {
        return ToVisibility(kind == TextDiffRowKind.Collapsed);
    }

    public static Visibility LineVisibility(TextDiffRowKind kind)
    {
        return ToVisibility(kind != TextDiffRowKind.Collapsed);
    }

    private static Visibility ToVisibility(bool isVisible)
    {
        return isVisible ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string Format(string format, int? number)
    {
        return string.Format(CultureInfo.CurrentCulture, format, number);
    }

    private static string Format(string format, int? first, int? second)
    {
        return string.Format(CultureInfo.CurrentCulture, format, first, second);
    }
}
