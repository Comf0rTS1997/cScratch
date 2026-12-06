namespace cScratch.Core.Diff;

/// <summary>Line boundaries of one input split on CRLF, LF and CR the way an editor numbers lines; an empty text has none.</summary>
internal sealed class TextDiffLineTable
{
    private const int CancellationCheckInterval = 4096;
    private const char LineFeed = '\n';
    private const char CarriageReturn = '\r';
    private const int SingleEndingLength = 1;
    private const int PairEndingLength = 2;

    private readonly int[] starts;
    private readonly int[] contentEnds;
    private readonly TextDiffLineEnding[] endings;

    private TextDiffLineTable(string text, int[] starts, int[] contentEnds, TextDiffLineEnding[] endings, int count)
    {
        Text = text;
        this.starts = starts;
        this.contentEnds = contentEnds;
        this.endings = endings;
        Count = count;
    }

    public string Text { get; }

    public int Count { get; }

    public static TextDiffLineTable Split(string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return new TextDiffLineTable(text, [], [], [], 0);
        }

        ReadOnlySpan<char> span = text;

        // CRLF counts twice here, so this only over-allocates and never under-allocates.
        int capacity = span.Count(LineFeed) + span.Count(CarriageReturn) + 1;
        int[] starts = new int[capacity];
        int[] contentEnds = new int[capacity];
        TextDiffLineEnding[] endings = new TextDiffLineEnding[capacity];
        int count = 0;
        int position = 0;
        while (true)
        {
            if (count % CancellationCheckInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            int relative = span[position..].IndexOfAny(CarriageReturn, LineFeed);
            int contentEnd = relative < 0 ? span.Length : position + relative;
            TextDiffLineEnding ending = relative < 0 ? TextDiffLineEnding.None : EndingAt(span, contentEnd);
            starts[count] = position;
            contentEnds[count] = contentEnd;
            endings[count] = ending;
            count++;
            if (ending == TextDiffLineEnding.None)
            {
                return new TextDiffLineTable(text, starts, contentEnds, endings, count);
            }

            position = contentEnd + LengthOf(ending);
        }
    }

    public int GetStart(int line)
    {
        return starts[line];
    }

    public int GetContentLength(int line)
    {
        return contentEnds[line] - starts[line];
    }

    public ReadOnlySpan<char> GetContent(int line)
    {
        return Text.AsSpan(starts[line], contentEnds[line] - starts[line]);
    }

    public string GetText(int line)
    {
        return Text.Substring(starts[line], contentEnds[line] - starts[line]);
    }

    public TextDiffLineEnding GetLineEnding(int line)
    {
        return endings[line];
    }

    private static TextDiffLineEnding EndingAt(ReadOnlySpan<char> text, int index)
    {
        if (text[index] == LineFeed)
        {
            return TextDiffLineEnding.LineFeed;
        }

        bool isPair = index + 1 < text.Length && text[index + 1] == LineFeed;
        return isPair ? TextDiffLineEnding.CarriageReturnLineFeed : TextDiffLineEnding.CarriageReturn;
    }

    private static int LengthOf(TextDiffLineEnding ending)
    {
        return ending switch
        {
            TextDiffLineEnding.None => 0,
            TextDiffLineEnding.CarriageReturnLineFeed => PairEndingLength,
            _ => SingleEndingLength
        };
    }
}
