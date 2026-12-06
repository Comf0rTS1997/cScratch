using System.Collections.Frozen;

namespace cScratch.Core.Tools.Barcodes;

/// <summary>Checks the text against the character and length rules of each symbology before any encoding.</summary>
internal static class BarcodeTextRules
{
    private const int Ean8BodyLength = 7;
    private const int Ean13BodyLength = 12;
    private const int UpcABodyLength = 11;
    private const int UpcELength = 7;
    private const int MaxListedCharacters = 5;
    private const char FirstPrintableAscii = ' ';
    private const char LastPrintableAscii = '~';
    private const string Code39Characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";
    private const string Code39Description = "uppercase letters, digits, space and - . $ / + %";
    private const string CodabarBodyCharacters = "0123456789-$:/.+";
    private const string CodabarBodyDescription = "digits and - $ : / . +";
    private const string CodabarGuardLetters = "ABCD";
    private const string Code128Description = "printable ASCII (letters, digits, punctuation and space)";
    private const char LastLatin1 = (char)0xFF;
    private const string Latin1Description = "Latin-1 text (Western European letters, digits and punctuation)";
    private const string HexCharacters = "0123456789ABCDEF";
    private const string HexDescription = "the digits 0-9 and the letters A-F";
    private const string UpcENumberSystems = "01";

    private static readonly FrozenDictionary<BarcodeFormat, TextRule> rules = new Dictionary<BarcodeFormat, TextRule>
    {
        [BarcodeFormat.Ean8] = (name, text, problems) => CheckGs1(name, text, Ean8BodyLength, problems),
        [BarcodeFormat.Ean13] = (name, text, problems) => CheckGs1(name, text, Ean13BodyLength, problems),
        [BarcodeFormat.UpcA] = (name, text, problems) => CheckGs1(name, text, UpcABodyLength, problems),
        [BarcodeFormat.UpcE] = CheckUpcE,
        [BarcodeFormat.Itf] = CheckItf,
        [BarcodeFormat.Msi] = CheckDigitsOnly,
        [BarcodeFormat.Code39] = CheckCode39,
        [BarcodeFormat.Code93] = CheckCode39,
        [BarcodeFormat.Codabar] = CheckCodabar,
        [BarcodeFormat.Code128] = CheckCode128,
        [BarcodeFormat.Plessey] = CheckPlessey,
        [BarcodeFormat.DataMatrix] = CheckLatin1,
    }.ToFrozenDictionary();

    private delegate void TextRule(string name, string text, List<string> problems);

    /// <summary>Lists what is wrong with the text for the format; empty when the rules pass.</summary>
    internal static List<string> Check(BarcodeFormat format, string text)
    {
        var problems = new List<string>();
        if (string.IsNullOrEmpty(text))
        {
            problems.Add("Enter some text to encode.");
            return problems;
        }

        if (rules.TryGetValue(format, out TextRule? rule))
        {
            rule(BarcodeCatalog.Describe(format).DisplayName, text, problems);
        }

        return problems;
    }

    private static void CheckGs1(string name, string text, int bodyLength, List<string> problems)
    {
        if (!RequireDigits(name, text, problems))
        {
            return;
        }

        if (text.Length != bodyLength && text.Length != bodyLength + 1)
        {
            problems.Add($"{name} needs {bodyLength} or {bodyLength + 1} digits, but the text has {text.Length}.");
            return;
        }

        if (text.Length == bodyLength + 1)
        {
            CheckSuppliedDigit(name, text, BarcodeCheckDigit.ForBody(text[..bodyLength]), problems);
        }
    }

    private static void CheckUpcE(string name, string text, List<string> problems)
    {
        if (!RequireDigits(name, text, problems))
        {
            return;
        }

        if (text.Length != UpcELength && text.Length != UpcELength + 1)
        {
            problems.Add($"{name} needs {UpcELength} or {UpcELength + 1} digits, but the text has {text.Length}.");
            return;
        }

        if (!UpcENumberSystems.Contains(text[0]))
        {
            problems.Add($"{name} must start with the number system digit 0 or 1, not {text[0]}.");
            return;
        }

        if (text.Length == UpcELength + 1)
        {
            CheckSuppliedDigit(name, text, BarcodeCheckDigit.ForUpcE(text[..UpcELength]), problems);
        }
    }

    private static void CheckSuppliedDigit(string name, string text, char expected, List<string> problems)
    {
        if (text[^1] != expected)
        {
            problems.Add($"The check digit of {name} should be {expected}, not {text[^1]}.");
        }
    }

    private static void CheckItf(string name, string text, List<string> problems)
    {
        if (RequireDigits(name, text, problems) && text.Length % 2 != 0)
        {
            problems.Add($"{name} needs an even number of digits, but the text has {text.Length}.");
        }
    }

    private static void CheckDigitsOnly(string name, string text, List<string> problems)
    {
        RequireDigits(name, text, problems);
    }

    private static bool RequireDigits(string name, string text, List<string> problems)
    {
        if (text.All(char.IsAsciiDigit))
        {
            return true;
        }

        problems.Add($"{name} accepts the digits 0-9 only.");
        return false;
    }

    private static void CheckCode39(string name, string text, List<string> problems)
    {
        CheckUppercaseSet(name, text, Code39Characters, Code39Description, problems);
    }

    private static void CheckPlessey(string name, string text, List<string> problems)
    {
        CheckUppercaseSet(name, text, HexCharacters, HexDescription, problems);
    }

    private static void CheckUppercaseSet(string name, string text, string allowed, string description, List<string> problems)
    {
        if (text.Any(char.IsAsciiLetterLower))
        {
            problems.Add($"{name} has no lowercase letters; use uppercase.");
        }

        ReportUnsupported(name, text.Where(character => !char.IsAsciiLetterLower(character)), allowed.Contains, description, problems);
    }

    private static void CheckCodabar(string name, string text, List<string> problems)
    {
        bool startsWithGuard = IsCodabarGuard(text[0]);
        bool endsWithGuard = text.Length > 1 && IsCodabarGuard(text[^1]);
        if (startsWithGuard != endsWithGuard)
        {
            problems.Add($"{name} start and stop letters (A-D) must come as a pair, as in A123B.");
            return;
        }

        string body = startsWithGuard ? text[1..^1] : text;
        if (body.Length == 0)
        {
            problems.Add($"{name} needs at least one character between the start and stop letters.");
            return;
        }

        ReportUnsupported(name, body, CodabarBodyCharacters.Contains, CodabarBodyDescription, problems);
    }

    private static bool IsCodabarGuard(char character)
    {
        return CodabarGuardLetters.Contains(char.ToUpperInvariant(character));
    }

    private static void CheckCode128(string name, string text, List<string> problems)
    {
        ReportUnsupported(name, text, IsPrintableAscii, Code128Description, problems);
    }

    private static void CheckLatin1(string name, string text, List<string> problems)
    {
        ReportUnsupported(name, text, character => character <= LastLatin1, Latin1Description, problems);
    }

    private static void ReportUnsupported(string name, IEnumerable<char> candidates, Func<char, bool> isAllowed, string description, List<string> problems)
    {
        char[] offenders = candidates.Where(character => !isAllowed(character)).Distinct().ToArray();
        if (offenders.Length == 0)
        {
            return;
        }

        string listed = string.Join(", ", offenders.Take(MaxListedCharacters).Select(Describe));
        string more = offenders.Length > MaxListedCharacters ? " and more" : string.Empty;
        problems.Add($"{name} can't encode {listed}{more}; it accepts {description}.");
    }

    private static bool IsPrintableAscii(char character)
    {
        return character is >= FirstPrintableAscii and <= LastPrintableAscii;
    }

    private static string Describe(char character)
    {
        bool showable = !char.IsControl(character) && !char.IsSurrogate(character);
        return showable ? $"'{character}'" : $"U+{(int)character:X4}";
    }
}
