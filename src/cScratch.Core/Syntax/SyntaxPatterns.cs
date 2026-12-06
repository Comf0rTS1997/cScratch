// Ported from the original Swift lexer (MIT, Copyright (c) 2019 Ivan Mathy).
using System.Text.RegularExpressions;

namespace cScratch.Core.Syntax;

/// <summary>The original lexer patterns, with ICU-only semantics spelled out so .NET matches the same ranges.</summary>
internal static partial class SyntaxPatterns
{
    private const int MatchTimeoutMilliseconds = 250;

    private const RegexOptions CaseInsensitive = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private const RegexOptions CaseInsensitiveDotAll = CaseInsensitive | RegexOptions.Singleline;

    // ICU's "." stops at every line terminator, while .NET's stops only at "\n" and would run across "\r" lines.
    private const string IcuLineCharacter = @"[^\n\v\f\r\u0085  ]";

    // ICU's "$" without multiline also matches before any final line terminator, not only before "\n".
    private const string IcuEndOfInput = @"(?=(?:\r\n|[\n\v\f\r\u0085  ])?\z)";

    private const string NumberPattern = @"\b(?:0x[a-f0-9]+|(?:\d(?:_\d+)*\d*(?:\.\d*)?|\.\d\+)(?:e[+\-]?\d+)?)\b";
    private const string CommonAttributesPattern = @"\b(var|val|let|if|else|export|import|return|static|fun|function|func|class|open|new|as|where|select|delete|add|limit|update|insert)\b";
    private const string MoreAttributesPattern = @"\b(true|false|to|string|int|float|double|bool|boolean|from)\b";
    private const string UtcDatePattern = @"(?:(Sun|Mon|Tue|Wed|Thu|Fri|Sat),\s+)?(0[1-9]|[1-2]?[0-9]|3[01])\s+(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\s+(19[0-9]{2}|[2-9][0-9]{3})\s+(2[0-3]|[0-1][0-9]):([0-5][0-9])(?::(60|[0-5][0-9]))?\s+([-\+][0-9]{2}[0-5][0-9]|(?:UT|GMT|(?:E|C|M|P)(?:ST|DT)|[A-IK-Z]))";
    private const string Md5Pattern = "[a-f0-9]{32}";
    private const string TagPattern = "<(?:" + IcuLineCharacter + @"*?)\b[^>]*\/?>";
    private const string JsonLabelPattern = @"""([^""]+?)""\s*(?=:)";
    private const string QuotesPattern = @"([""'`])(?:\\(?:\r\n|[\s\S])|(?!\1)[^\\\r\n])*\1";
    private const string TripleQuotesPattern = @"("""""")(.*?)("""""")";
    private const string LineCommentPattern = @"(?=(\/\/" + IcuLineCharacter + "*))";
    private const string BlockCommentPattern = @"(?=(\/\*[\s\S]*?(?:\*\/|" + IcuEndOfInput + ")))";
    private const string HtmlCommentPattern = @"<!--[\s\S]*?-->";

    [GeneratedRegex(NumberPattern, CaseInsensitive, MatchTimeoutMilliseconds)]
    public static partial Regex Number { get; }

    [GeneratedRegex(CommonAttributesPattern, CaseInsensitive, MatchTimeoutMilliseconds)]
    public static partial Regex CommonAttributes { get; }

    [GeneratedRegex(MoreAttributesPattern, CaseInsensitive, MatchTimeoutMilliseconds)]
    public static partial Regex MoreAttributes { get; }

    [GeneratedRegex(UtcDatePattern, CaseInsensitive, MatchTimeoutMilliseconds)]
    public static partial Regex UtcDate { get; }

    [GeneratedRegex(Md5Pattern, CaseInsensitive, MatchTimeoutMilliseconds)]
    public static partial Regex Md5 { get; }

    [GeneratedRegex(TagPattern, CaseInsensitive, MatchTimeoutMilliseconds)]
    public static partial Regex Tag { get; }

    [GeneratedRegex(JsonLabelPattern, CaseInsensitive, MatchTimeoutMilliseconds)]
    public static partial Regex JsonLabel { get; }

    [GeneratedRegex(QuotesPattern, CaseInsensitive, MatchTimeoutMilliseconds)]
    public static partial Regex Quotes { get; }

    [GeneratedRegex(TripleQuotesPattern, CaseInsensitiveDotAll, MatchTimeoutMilliseconds)]
    public static partial Regex TripleQuotes { get; }

    [GeneratedRegex(LineCommentPattern, CaseInsensitive, MatchTimeoutMilliseconds)]
    public static partial Regex LineComment { get; }

    [GeneratedRegex(BlockCommentPattern, RegexOptions.Singleline, MatchTimeoutMilliseconds)]
    public static partial Regex BlockComment { get; }

    [GeneratedRegex(HtmlCommentPattern, CaseInsensitiveDotAll, MatchTimeoutMilliseconds)]
    public static partial Regex HtmlComment { get; }
}
