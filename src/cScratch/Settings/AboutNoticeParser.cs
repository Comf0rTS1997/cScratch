using System.Text.RegularExpressions;

namespace cScratch.Settings;

/// <summary>Splits the third-party notices markdown at its "## " headings, one entry per dependency.</summary>
public static partial class AboutNoticeParser
{
    private const string EntryHeadingPrefix = "## ";
    private const string TitleHeadingPrefix = "# ";
    private const string RuleLine = "---";
    private const string BacktickFence = "```";
    private const string TildeFence = "~~~";
    private const string ApacheName = "apache";
    private const string ApacheLicence = "Apache-2.0";
    private const string MitName = "mit";
    private const string MitLicence = "MIT";
    private const string BsdName = "bsd";
    private const string ThreeClauseMarker = "3";
    private const string TwoClauseMarker = "2";
    private const string ThreeClauseBsdLicence = "BSD-3-Clause";
    private const string TwoClauseBsdLicence = "BSD-2-Clause";
    private const string UnicodeName = "unicode";
    private const string UnicodeVersionMarker = "v3";
    private const string UnicodeLicence = "Unicode-3.0";

    public static AboutNoticeDocument Parse(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        List<string> intro = [];
        List<(string Name, List<string> Lines)> sections = [];
        bool inFence = false;
        foreach (string line in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            bool isFence = IsFence(line);
            if (!inFence && line.StartsWith(EntryHeadingPrefix, StringComparison.Ordinal))
            {
                sections.Add((line[EntryHeadingPrefix.Length..].Trim(), []));
            }
            else if (sections.Count == 0)
            {
                AddIntroLine(intro, line, inFence);
            }
            else if (!isFence)
            {
                sections[^1].Lines.Add(line);
            }

            inFence ^= isFence;
        }

        return new AboutNoticeDocument(string.Join('\n', intro), [.. sections.Select(section => CreateEntry(section.Name, section.Lines))]);
    }

    /// <summary>Shortens a licence name from the notices to the form shown on a badge, such as "Apache License 2.0" to "Apache-2.0".</summary>
    public static string NormalizeLicence(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        string trimmed = name.Trim();
        if (Contains(trimmed, ApacheName))
        {
            return Contains(trimmed, TwoClauseMarker) ? ApacheLicence : trimmed;
        }

        if (Contains(trimmed, BsdName))
        {
            return Contains(trimmed, ThreeClauseMarker) ? ThreeClauseBsdLicence : Contains(trimmed, TwoClauseMarker) ? TwoClauseBsdLicence : trimmed;
        }

        if (Contains(trimmed, UnicodeName))
        {
            return Contains(trimmed, UnicodeVersionMarker) ? UnicodeLicence : trimmed;
        }

        return trimmed.StartsWith(MitName, StringComparison.OrdinalIgnoreCase) ? MitLicence : trimmed;
    }

    [GeneratedRegex(@"^\s*[-*]\s*Licen[cs]e\s*:\s*(?<name>.+?)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LicenceLinePattern();

    private static bool Contains(string text, string part)
    {
        return text.Contains(part, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsFence(string line)
    {
        string trimmed = line.TrimStart();
        return trimmed.StartsWith(BacktickFence, StringComparison.Ordinal) || trimmed.StartsWith(TildeFence, StringComparison.Ordinal);
    }

    private static void AddIntroLine(List<string> intro, string line, bool inFence)
    {
        // The page has its own heading, and the rule between the introduction and the entries means nothing without them.
        bool isDecoration = !inFence && (line.StartsWith(TitleHeadingPrefix, StringComparison.Ordinal) || line.Trim() == RuleLine);
        if (!isDecoration)
        {
            intro.Add(line);
        }
    }

    private static AboutNoticeEntry CreateEntry(string name, List<string> lines)
    {
        string licence = lines
            .Select(line => LicenceLinePattern().Match(line))
            .Where(match => match.Success)
            .Select(match => NormalizeLicence(match.Groups["name"].Value))
            .FirstOrDefault() ?? string.Empty;
        return new AboutNoticeEntry(name, licence, Trim(lines));
    }

    /// <summary>Drops the blank lines and the separator rule around the section, which belong to the markdown layout and not to the text.</summary>
    private static string Trim(List<string> lines)
    {
        int start = 0;
        int end = lines.Count;
        while (start < end && IsPadding(lines[start]))
        {
            start++;
        }

        while (end > start && IsPadding(lines[end - 1]))
        {
            end--;
        }

        return string.Join('\n', lines.Skip(start).Take(end - start));
    }

    private static bool IsPadding(string line)
    {
        return string.IsNullOrWhiteSpace(line) || line.Trim() == RuleLine;
    }
}
