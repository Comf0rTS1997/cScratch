using System.Runtime.InteropServices;

namespace cScratch.Core.Editing;

/// <summary>Start offsets of the logical lines of a '\n' text that follows edits instead of being rebuilt after each one.</summary>
public sealed class EditLineTable
{
    private const char LineFeed = '\n';

    private readonly List<int> starts = [0];

    public int LineCount => starts.Count;

    public int TextLength { get; private set; }

    public void Rebuild(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        starts.Clear();
        starts.Add(0);
        int index = text.IndexOf(LineFeed);
        while (index >= 0)
        {
            starts.Add(index + 1);
            index = text.IndexOf(LineFeed, index + 1);
        }

        TextLength = text.Length;
    }

    public int GetLineStart(int line)
    {
        return starts[line];
    }

    /// <summary>End of the line including its line feed, or the text length for the last line.</summary>
    public int GetLineEnd(int line)
    {
        return line + 1 < starts.Count ? starts[line + 1] : TextLength;
    }

    /// <summary>Length of the line without its line feed.</summary>
    public int GetLineLength(int line)
    {
        return line + 1 < starts.Count ? starts[line + 1] - starts[line] - 1 : TextLength - starts[line];
    }

    /// <summary>Zero-based line containing the position; positions outside the text clamp to the first or last line.</summary>
    public int GetLineOfPosition(int position)
    {
        int found = CollectionsMarshal.AsSpan(starts).BinarySearch(Math.Clamp(position, 0, TextLength));
        return found >= 0 ? found : ~found - 1;
    }

    /// <summary>Follows one replacement of removedLength characters at start; the start refers to the text after the changes applied before it.</summary>
    public EditLineChange Apply(int start, int removedLength, string insertedText)
    {
        ArgumentNullException.ThrowIfNull(insertedText);
        int firstLine = GetLineOfPosition(start);
        int lastLine = GetLineOfPosition(start + removedLength);
        int insertedLines = insertedText.AsSpan().Count(LineFeed);
        starts.RemoveRange(firstLine + 1, lastLine - firstLine);
        if (insertedLines > 0)
        {
            starts.InsertRange(firstLine + 1, FindNewLineStarts(start, insertedText, insertedLines));
        }

        ShiftFrom(firstLine + 1 + insertedLines, insertedText.Length - removedLength);
        TextLength += insertedText.Length - removedLength;
        return new EditLineChange(firstLine, lastLine - firstLine + 1, insertedLines + 1);
    }

    private static int[] FindNewLineStarts(int start, string insertedText, int count)
    {
        int[] found = new int[count];
        int index = insertedText.IndexOf(LineFeed);
        for (int item = 0; item < count; item++)
        {
            found[item] = start + index + 1;
            index = insertedText.IndexOf(LineFeed, index + 1);
        }

        return found;
    }

    private void ShiftFrom(int firstIndex, int delta)
    {
        if (delta == 0)
        {
            return;
        }

        Span<int> span = CollectionsMarshal.AsSpan(starts);
        for (int index = firstIndex; index < span.Length; index++)
        {
            span[index] += delta;
        }
    }
}
