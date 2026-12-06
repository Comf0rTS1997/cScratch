using System.IO.Hashing;
using System.Runtime.InteropServices;

namespace cScratch.Core.Diff;

/// <summary>Hashes every line once so the diff compares integers instead of strings.</summary>
internal sealed class TextDiffLineInterner : IEqualityComparer<TextDiffLineKey>
{
    private const int CancellationCheckInterval = 4096;
    private const char CollapsedWhitespace = ' ';
    private const int HighHalfShift = 32;

    private readonly TextDiffOptions options;
    private readonly StringComparison comparison;
    private char[] firstScratch = [];
    private char[] secondScratch = [];

    public TextDiffLineInterner(TextDiffOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options;
        comparison = options.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    }

    public TextDiffInternedLines Intern(TextDiffLineTable left, TextDiffLineTable right, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        Dictionary<TextDiffLineKey, int> ids = new(left.Count + right.Count, this);
        int[] leftIds = Assign(left, ids, cancellationToken);
        int[] rightIds = Assign(right, ids, cancellationToken);
        return new TextDiffInternedLines(leftIds, rightIds, ids.Count);
    }

    public bool Equals(TextDiffLineKey x, TextDiffLineKey y)
    {
        if (x.Hash != y.Hash)
        {
            return false;
        }

        if (!options.IgnoreLineEndings && x.Lines.GetLineEnding(x.Line) != y.Lines.GetLineEnding(y.Line))
        {
            return false;
        }

        ReadOnlySpan<char> first = Normalize(x.Lines.GetContent(x.Line), ref firstScratch);
        ReadOnlySpan<char> second = Normalize(y.Lines.GetContent(y.Line), ref secondScratch);
        return first.Equals(second, comparison);
    }

    public int GetHashCode(TextDiffLineKey key)
    {
        return key.Hash;
    }

    private int[] Assign(TextDiffLineTable lines, Dictionary<TextDiffLineKey, int> ids, CancellationToken cancellationToken)
    {
        int[] result = new int[lines.Count];
        for (int line = 0; line < lines.Count; line++)
        {
            if (line % CancellationCheckInterval == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            TextDiffLineKey key = new(lines, line, HashOf(lines, line));
            ref int id = ref CollectionsMarshal.GetValueRefOrAddDefault(ids, key, out bool exists);
            if (!exists)
            {
                id = ids.Count - 1;
            }

            result[line] = id;
        }

        return result;
    }

    private int HashOf(TextDiffLineTable lines, int line)
    {
        ReadOnlySpan<char> content = Normalize(lines.GetContent(line), ref firstScratch);
        int hash = options.IgnoreCase ? string.GetHashCode(content, comparison) : HashExactly(content);
        return options.IgnoreLineEndings ? hash : HashCode.Combine(hash, lines.GetLineEnding(line));
    }

    private static int HashExactly(ReadOnlySpan<char> content)
    {
        ulong hash = XxHash3.HashToUInt64(MemoryMarshal.AsBytes(content));
        return (int)hash ^ (int)(hash >> HighHalfShift);
    }

    /// <summary>Applies IgnoreWhitespace by trimming and collapsing runs; returns the content itself when the option is off.</summary>
    private ReadOnlySpan<char> Normalize(ReadOnlySpan<char> content, ref char[] scratch)
    {
        if (!options.IgnoreWhitespace)
        {
            return content;
        }

        ReadOnlySpan<char> trimmed = content.Trim();
        if (scratch.Length < trimmed.Length)
        {
            scratch = new char[Math.Max(trimmed.Length, scratch.Length * 2)];
        }

        int length = 0;
        bool previousWasWhitespace = false;
        foreach (char character in trimmed)
        {
            bool isWhitespace = char.IsWhiteSpace(character);
            if (!isWhitespace || !previousWasWhitespace)
            {
                scratch[length++] = isWhitespace ? CollapsedWhitespace : character;
            }

            previousWasWhitespace = isWhitespace;
        }

        return scratch.AsSpan(0, length);
    }
}
