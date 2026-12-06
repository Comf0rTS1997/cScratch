using System.Buffers;
using System.Runtime.InteropServices;
using System.Text;

namespace cScratch.Core.Diff;

/// <summary>Splits a line into code point or word tokens whose ids are equal exactly when the tokens compare equal under the options.</summary>
internal sealed class TextDiffTokenizer : IEqualityComparer<TextDiffTokenKey>
{
    private const int CollapsedWhitespaceId = ' ';
    private const int Underscore = '_';
    private const int MaxReusableWordCount = 1024;
    private const int LoneSurrogateLength = 1;

    // Word ids start above every Unicode scalar value so they never collide with single code point ids.
    private const int FirstWordId = 0x110000;

    private readonly TextDiffOptions options;
    private readonly StringComparison comparison;
    private Dictionary<TextDiffTokenKey, int> words;

    public TextDiffTokenizer(TextDiffOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options;
        comparison = options.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        words = new Dictionary<TextDiffTokenKey, int>(this);
    }

    /// <summary>Starts a new line pair; word ids are only comparable within one pair.</summary>
    public void BeginPair()
    {
        // Clear costs the dictionary's capacity, so drop one that a long line inflated.
        if (words.Count > MaxReusableWordCount)
        {
            words = new Dictionary<TextDiffTokenKey, int>(this);
            return;
        }

        words.Clear();
    }

    /// <summary>Fills tokens with ids and line-relative spans; IgnoreWhitespace leaves leading and trailing whitespace untokenized.</summary>
    public void Tokenize(string text, int lineStart, int lineLength, TextDiffTokenList tokens)
    {
        tokens.Clear();
        ReadOnlySpan<char> line = text.AsSpan(lineStart, lineLength);
        int position = 0;
        int end = line.Length;
        if (options.IgnoreWhitespace)
        {
            position = line.Length - line.TrimStart().Length;
            end = Math.Max(position, line.TrimEnd().Length);
        }

        while (position < end)
        {
            int length = MeasureToken(line[position..end], out TextDiffTokenKind kind, out int runeId);
            tokens.Add(IdOf(kind, runeId, text, lineStart + position, length), position, length);
            position += length;
        }
    }

    public bool Equals(TextDiffTokenKey x, TextDiffTokenKey y)
    {
        return x.Text.AsSpan(x.Start, x.Length).Equals(y.Text.AsSpan(y.Start, y.Length), comparison);
    }

    public int GetHashCode(TextDiffTokenKey key)
    {
        return key.Hash;
    }

    private int MeasureToken(ReadOnlySpan<char> rest, out TextDiffTokenKind kind, out int runeId)
    {
        int consumed = DecodeRune(rest, out Rune rune, out runeId);
        bool groupsWhitespace = options.IgnoreWhitespace || options.Granularity == TextDiffGranularity.Word;
        if (groupsWhitespace && Rune.IsWhiteSpace(rune))
        {
            kind = TextDiffTokenKind.Whitespace;
            return consumed + MeasureRun(rest[consumed..], Rune.IsWhiteSpace);
        }

        if (options.Granularity == TextDiffGranularity.Word && IsWordRune(rune))
        {
            kind = TextDiffTokenKind.Word;
            return consumed + MeasureRun(rest[consumed..], IsWordRune);
        }

        kind = TextDiffTokenKind.Single;
        return consumed;
    }

    /// <summary>Decodes one code point; a lone surrogate becomes its own one-unit token keyed by its raw value.</summary>
    private int DecodeRune(ReadOnlySpan<char> rest, out Rune rune, out int id)
    {
        if (Rune.DecodeFromUtf16(rest, out rune, out int consumed) != OperationStatus.Done)
        {
            id = rest[0];
            return LoneSurrogateLength;
        }

        id = options.IgnoreCase ? Rune.ToUpperInvariant(rune).Value : rune.Value;
        return consumed;
    }

    private static int MeasureRun(ReadOnlySpan<char> rest, Func<Rune, bool> belongs)
    {
        int length = 0;
        while (length < rest.Length && Rune.DecodeFromUtf16(rest[length..], out Rune rune, out int consumed) == OperationStatus.Done && belongs(rune))
        {
            length += consumed;
        }

        return length;
    }

    private static bool IsWordRune(Rune rune)
    {
        return Rune.IsLetterOrDigit(rune) || rune.Value == Underscore;
    }

    private int IdOf(TextDiffTokenKind kind, int runeId, string text, int start, int length)
    {
        if (kind == TextDiffTokenKind.Single)
        {
            return runeId;
        }

        if (kind == TextDiffTokenKind.Whitespace && options.IgnoreWhitespace)
        {
            return CollapsedWhitespaceId;
        }

        ReadOnlySpan<char> word = text.AsSpan(start, length);
        TextDiffTokenKey key = new(text, start, length, string.GetHashCode(word, comparison));
        ref int id = ref CollectionsMarshal.GetValueRefOrAddDefault(words, key, out bool exists);
        if (!exists)
        {
            id = FirstWordId + words.Count - 1;
        }

        return id;
    }
}
