namespace cScratch.Core.Tools.Colors;

/// <summary>The values inside the parentheses of a color function, split into channels and an optional alpha.</summary>
internal sealed record ColorConvertArguments(IReadOnlyList<ColorConvertToken> Components, ColorConvertToken? Alpha, bool IsLegacy)
{
    private const char CommaSeparator = ',';
    private const char AlphaSeparator = '/';

    /// <summary>Splits comma-separated legacy values or space-separated modern values with an optional slash alpha, and throws a syntax exception for anything else.</summary>
    public static ColorConvertArguments Parse(string label, string content, int componentCount, bool allowImplicitAlpha)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(content);
        string trimmed = content.Trim();
        if (trimmed.Length == 0)
        {
            throw new ColorConvertSyntaxException($"{label} has no values.");
        }

        return trimmed.Contains(CommaSeparator)
            ? ParseLegacy(label, trimmed, componentCount)
            : ParseModern(label, trimmed, componentCount, allowImplicitAlpha);
    }

    private static ColorConvertArguments ParseLegacy(string label, string content, int componentCount)
    {
        if (content.Contains(AlphaSeparator))
        {
            throw new ColorConvertSyntaxException($"{label} can't mix commas with a slash.");
        }

        List<ColorConvertToken> tokens = [.. content.Split(CommaSeparator).Select(part => ReadToken(label, part.Trim(), false))];
        if (tokens.Count != componentCount && tokens.Count != componentCount + 1)
        {
            throw new ColorConvertSyntaxException($"{label} takes {componentCount} values and an optional alpha, separated by commas.");
        }

        ColorConvertToken? alpha = tokens.Count > componentCount ? tokens[componentCount] : null;
        return new ColorConvertArguments(tokens.Take(componentCount).ToList(), alpha, true);
    }

    private static ColorConvertArguments ParseModern(string label, string content, int componentCount, bool allowImplicitAlpha)
    {
        string[] sides = content.Split(AlphaSeparator);
        if (sides.Length > 2)
        {
            throw new ColorConvertSyntaxException($"{label} has more than one slash.");
        }

        List<ColorConvertToken> tokens = [.. sides[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(part => ReadToken(label, part, true))];
        ColorConvertToken? alpha = null;
        if (sides.Length == 2)
        {
            alpha = ReadToken(label, sides[1].Trim(), true);
        }
        else if (allowImplicitAlpha && tokens.Count == componentCount + 1)
        {
            alpha = tokens[componentCount];
            tokens.RemoveAt(componentCount);
        }

        if (tokens.Count != componentCount)
        {
            throw new ColorConvertSyntaxException($"{label} takes {componentCount} values separated by spaces, then an optional / alpha.");
        }

        return new ColorConvertArguments(tokens, alpha, false);
    }

    private static ColorConvertToken ReadToken(string label, string text, bool allowNone)
    {
        if (!ColorConvertToken.TryParse(text, out ColorConvertToken token))
        {
            throw new ColorConvertSyntaxException(text.Length == 0 ? $"{label} has an empty value." : $"{label} can't read '{text}' as a value.");
        }

        if (token.Kind == ColorConvertTokenKind.None && !allowNone)
        {
            throw new ColorConvertSyntaxException($"{label} can only use none without commas.");
        }

        return token;
    }
}
