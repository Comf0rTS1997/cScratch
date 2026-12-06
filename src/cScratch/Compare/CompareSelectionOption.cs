using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Compare;

/// <summary>One editor selection offered as a compare side, with its mark colour and a one-line preview.</summary>
public sealed partial class CompareSelectionOption : ObservableObject
{
    private const int PreviewLength = 40;
    private const string TitleFormat = "Selection {0}";
    private const string AccessibleNameFormat = "{0}: {1}";
    private const string EmptyPreview = "(empty)";
    private const char Ellipsis = '…';
    private const char Space = ' ';

    public CompareSelectionOption(int number, string text, int colorIndex)
    {
        ArgumentNullException.ThrowIfNull(text);
        Number = number;
        Text = text;
        ColorIndex = colorIndex;
        Title = string.Format(CultureInfo.CurrentCulture, TitleFormat, number);
        Preview = BuildPreview(text);
    }

    /// <summary>1-based position in the order the selections were made.</summary>
    public int Number { get; }

    public string Text { get; private set; }

    public string Title { get; }

    [ObservableProperty]
    public partial int ColorIndex { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    public partial string Preview { get; private set; }

    public string AccessibleName => string.Format(CultureInfo.CurrentCulture, AccessibleNameFormat, Title, Preview);

    /// <summary>Takes over another selection's text and colour in place, so a picker showing this option keeps it selected; returns whether either differed.</summary>
    public bool Update(string text, int colorIndex)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text == Text && colorIndex == ColorIndex)
        {
            return false;
        }

        Text = text;
        ColorIndex = colorIndex;
        Preview = BuildPreview(text);
        return true;
    }

    private static string BuildPreview(string text)
    {
        StringBuilder preview = new(PreviewLength + 1);
        bool pendingSpace = false;
        foreach (char character in text)
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = preview.Length > 0;
                continue;
            }

            if (preview.Length + (pendingSpace ? 1 : 0) >= PreviewLength)
            {
                return Truncate(preview);
            }

            if (pendingSpace)
            {
                preview.Append(Space);
                pendingSpace = false;
            }

            preview.Append(character);
        }

        return preview.Length == 0 ? EmptyPreview : preview.ToString();
    }

    private static string Truncate(StringBuilder preview)
    {
        // A preview cut between the halves of a surrogate pair would render a replacement box.
        if (char.IsHighSurrogate(preview[^1]))
        {
            preview.Length--;
        }

        return preview.Append(Ellipsis).ToString();
    }
}
