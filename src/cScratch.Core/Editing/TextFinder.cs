using System.Text.RegularExpressions;
using cScratch.Core.Scripting;

namespace cScratch.Core.Editing;

/// <summary>Ordinal text search with optional whole-word and regular-expression modes, built to scan a 20 MB text in one pass.</summary>
public sealed class TextFinder : ITextFinder
{
    /// <summary>Matches kept at most; a find bar cannot show more, and the list would cost memory for nothing.</summary>
    public const int MaxMatches = 100_000;

    /// <summary>Longest a regular expression may take, so a pathological pattern cannot freeze the search.</summary>
    public static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    private const string TimeoutMessage = "The regular expression took too long to run.";

    public TextFindResult FindAll(string text, string query, TextFindOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(options);
        if (query.Length == 0)
        {
            return new TextFindResult([], false, null);
        }

        return options.UseRegex ? FindRegex(text, query, options, cancellationToken) : FindOrdinal(text, query, options, cancellationToken);
    }

    private static TextFindResult FindOrdinal(string text, string query, TextFindOptions options, CancellationToken cancellationToken)
    {
        StringComparison comparison = options.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        bool needsLeftBoundary = options.WholeWord && IsWordCharacter(query[0]);
        bool needsRightBoundary = options.WholeWord && IsWordCharacter(query[^1]);
        MatchCollector collector = new();
        int searchFrom = 0;
        while (searchFrom <= text.Length - query.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int found = text.AsSpan(searchFrom).IndexOf(query, comparison);
            if (found < 0)
            {
                break;
            }

            int start = searchFrom + found;
            if (IsWordBoundaryRespected(text, start, query.Length, needsLeftBoundary, needsRightBoundary))
            {
                if (!collector.TryAdd(start, query.Length))
                {
                    break;
                }

                searchFrom = start + query.Length;
            }
            else
            {
                searchFrom = start + 1;
            }
        }

        return collector.ToResult();
    }

    private static TextFindResult FindRegex(string text, string query, TextFindOptions options, CancellationToken cancellationToken)
    {
        Regex regex;
        try
        {
            regex = CreateRegex(query, options);
        }
        catch (ArgumentException exception)
        {
            return new TextFindResult([], false, exception.Message);
        }

        MatchCollector collector = new();
        try
        {
            foreach (ValueMatch match in regex.EnumerateMatches(text))
            {
                cancellationToken.ThrowIfCancellationRequested();

                // An empty match such as ^ or a* between letters selects nothing, so it is not a result.
                if (match.Length > 0 && !collector.TryAdd(match.Index, match.Length))
                {
                    break;
                }
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return new TextFindResult([], false, TimeoutMessage);
        }

        return collector.ToResult();
    }

    private static Regex CreateRegex(string query, TextFindOptions options)
    {
        string pattern = options.WholeWord ? $@"\b(?:{query})\b" : query;
        RegexOptions regexOptions = RegexOptions.CultureInvariant | RegexOptions.Multiline;
        if (!options.MatchCase)
        {
            regexOptions |= RegexOptions.IgnoreCase;
        }

        return new Regex(pattern, regexOptions, RegexTimeout);
    }

    private static bool IsWordCharacter(char character)
    {
        return char.IsLetterOrDigit(character) || character == '_';
    }

    private static bool IsWordBoundaryRespected(string text, int start, int length, bool needsLeftBoundary, bool needsRightBoundary)
    {
        if (needsLeftBoundary && start > 0 && IsWordCharacter(text[start - 1]))
        {
            return false;
        }

        int end = start + length;
        return !(needsRightBoundary && end < text.Length && IsWordCharacter(text[end]));
    }

    /// <summary>Collects matches up to the cap and notes whether one more was found beyond it.</summary>
    private sealed class MatchCollector
    {
        private readonly List<ScriptTextSpan> matches = [];
        private bool isTruncated;

        public bool TryAdd(int start, int length)
        {
            if (matches.Count >= MaxMatches)
            {
                isTruncated = true;
                return false;
            }

            matches.Add(new ScriptTextSpan(start, length));
            return true;
        }

        public TextFindResult ToResult()
        {
            return new TextFindResult(matches, isTruncated, null);
        }
    }
}
