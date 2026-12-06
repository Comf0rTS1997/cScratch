using System.Text;
using cScratch.Core.Editing;

namespace cScratch.Core.FileDrop;

/// <summary>Joins the texts of dropped files in drop order, with a line break between two of them when the earlier one does not end in one.</summary>
public sealed class FileDropTextJoiner
{
    private const char LineFeed = '\n';

    private readonly int maxLength;
    private readonly StringBuilder joined = new();
    private bool isFull;

    public FileDropTextJoiner(int maxLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);
        this.maxLength = maxLength;
    }

    /// <summary>The joined text, with every line break as '\n'.</summary>
    public string Text => joined.ToString();

    /// <summary>Adds the next text; false once it would pass the limit, after which nothing more is added.</summary>
    public bool TryAppend(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (isFull)
        {
            return false;
        }

        string normalized = EditLineBreaks.Normalize(text);
        if (normalized.Length == 0)
        {
            return true;
        }

        bool needsBreak = joined.Length > 0 && joined[^1] != LineFeed;
        if (joined.Length + (needsBreak ? 1 : 0) + normalized.Length > maxLength)
        {
            isFull = true;
            return false;
        }

        if (needsBreak)
        {
            joined.Append(LineFeed);
        }

        joined.Append(normalized);
        return true;
    }
}
