using System.Globalization;

namespace cScratch.Core.Tools.Colors;

/// <summary>Reads one color from text: hex, CSS functions, CSS names, bare channel lists, hsv() and cmyk().</summary>
public static class ColorConvertParser
{
    /// <summary>The longest text read as a color; a color literal is far shorter, so anything longer is not parsed.</summary>
    public const int MaxTextLength = 256;

    private const string EmptyMessage = "There is no color to read.";
    private const string HexPrefix = "#";
    private const string ArgbPrefix = "0x";
    private const char FunctionOpen = '(';
    private const char FunctionClose = ')';
    private const int RgbDigits = 6;
    private const int ArgbDigits = 8;
    private const int ShortRgbDigits = 3;
    private const int ShortRgbaDigits = 4;
    private const int ChannelCount = 3;
    private const int ChannelCountWithAlpha = 4;
    private const int ByteBits = 8;
    private const int NibbleBits = 4;
    private const int ByteMask = 0xFF;
    private const int NibbleMask = 0xF;
    private const double RgbRange = 255;

    private static readonly char[] ListSeparators = [',', ' ', '\t', '\r', '\n'];

    /// <summary>Reads the text as one color, ignoring case and surrounding whitespace; on failure the error says why.</summary>
    public static bool TryParse(string text, out ColorConvertColor color, out string error)
    {
        ArgumentNullException.ThrowIfNull(text);
        color = default;
        error = string.Empty;
        string trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            error = EmptyMessage;
            return false;
        }

        if (trimmed.Length > MaxTextLength)
        {
            error = $"A color is at most {MaxTextLength} characters long.";
            return false;
        }

        try
        {
            color = ParseText(trimmed.ToLowerInvariant());
            return true;
        }
        catch (ColorConvertSyntaxException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    private static ColorConvertColor ParseText(string text)
    {
        if (text.StartsWith(HexPrefix, StringComparison.Ordinal))
        {
            return ParseHex(text[HexPrefix.Length..]);
        }

        if (text.StartsWith(ArgbPrefix, StringComparison.Ordinal))
        {
            return ParseArgb(text[ArgbPrefix.Length..]);
        }

        if (text.Contains(FunctionOpen))
        {
            return ParseFunction(text);
        }

        if (text == ColorConvertNamedColors.Transparent)
        {
            return ColorConvertColor.FromSrgbBytes(0, 0, 0, 0);
        }

        if (ColorConvertNamedColors.TryGetRgb(text, out int rgb))
        {
            return FromRgb(rgb);
        }

        return IsBareHex(text) ? ParseHex(text) : ParseChannelList(text);
    }

    private static ColorConvertColor ParseHex(string digits)
    {
        RequireHexDigits(digits);
        return digits.Length switch
        {
            ShortRgbDigits => FromNibbles(digits, false),
            ShortRgbaDigits => FromNibbles(digits, true),
            RgbDigits => FromRgb(ParseInt(digits)),
            ArgbDigits => FromRgba(ParseInt(digits)),
            _ => throw new ColorConvertSyntaxException($"A hex color has 3, 4, 6 or 8 digits, not {digits.Length}.")
        };
    }

    private static ColorConvertColor ParseArgb(string digits)
    {
        RequireHexDigits(digits);
        return digits.Length switch
        {
            RgbDigits => FromRgb(ParseInt(digits)),
            ArgbDigits => FromArgb(ParseInt(digits)),
            _ => throw new ColorConvertSyntaxException($"A 0x color has 6 digits for RRGGBB or 8 for AARRGGBB, not {digits.Length}.")
        };
    }

    private static ColorConvertColor ParseFunction(string text)
    {
        int open = text.IndexOf(FunctionOpen);
        string name = text[..open].Trim();
        if (!text.EndsWith(FunctionClose))
        {
            throw new ColorConvertSyntaxException($"{name}( is missing its closing parenthesis.");
        }

        string content = text[(open + 1)..^1];
        if (content.Contains(FunctionOpen) || content.Contains(FunctionClose))
        {
            throw new ColorConvertSyntaxException($"{name}() can't contain other functions or extra parentheses.");
        }

        return ColorConvertFunctionParser.Parse(name, content);
    }

    private static ColorConvertColor ParseChannelList(string text)
    {
        string[] parts = text.Split(ListSeparators, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is not (ChannelCount or ChannelCountWithAlpha))
        {
            throw new ColorConvertSyntaxException($"'{text}' isn't a color name, a hex value or a list of 3 or 4 channel values.");
        }

        double[] numbers = new double[parts.Length];
        for (int index = 0; index < parts.Length; index++)
        {
            if (!ColorConvertToken.TryParse(parts[index], out ColorConvertToken token) || token.Kind != ColorConvertTokenKind.Number)
            {
                throw new ColorConvertSyntaxException($"'{text}' isn't a color name, a hex value or a list of plain numbers.");
            }

            numbers[index] = token.Value;
        }

        double alpha = numbers.Length == ChannelCountWithAlpha ? Math.Clamp(numbers[ChannelCount], 0, 1) : 1;
        return ColorConvertColor.FromSrgb(Channel(numbers[0]), Channel(numbers[1]), Channel(numbers[2]), alpha);
    }

    private static double Channel(double value)
    {
        return Math.Clamp(value, 0, RgbRange) / RgbRange;
    }

    private static bool IsBareHex(string text)
    {
        return text.Length is ShortRgbDigits or ShortRgbaDigits or RgbDigits or ArgbDigits && text.All(char.IsAsciiHexDigit);
    }

    private static void RequireHexDigits(string digits)
    {
        if (digits.Length == 0 || !digits.All(char.IsAsciiHexDigit))
        {
            throw new ColorConvertSyntaxException("A hex color uses only the digits 0 to 9 and the letters a to f.");
        }
    }

    private static int ParseInt(string digits)
    {
        return int.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    }

    private static ColorConvertColor FromNibbles(string digits, bool hasAlpha)
    {
        int value = ParseInt(digits);
        int alphaNibble = hasAlpha ? value & NibbleMask : NibbleMask;
        int rgb = hasAlpha ? value >> NibbleBits : value;
        return ColorConvertColor.FromSrgbBytes(
            Expand((rgb >> (2 * NibbleBits)) & NibbleMask),
            Expand((rgb >> NibbleBits) & NibbleMask),
            Expand(rgb & NibbleMask),
            Expand(alphaNibble));
    }

    private static byte Expand(int nibble)
    {
        return (byte)((nibble << NibbleBits) | nibble);
    }

    private static ColorConvertColor FromRgb(int rgb)
    {
        return ColorConvertColor.FromSrgbBytes((byte)((rgb >> (2 * ByteBits)) & ByteMask), (byte)((rgb >> ByteBits) & ByteMask), (byte)(rgb & ByteMask), ByteMask);
    }

    private static ColorConvertColor FromRgba(int rgba)
    {
        return ColorConvertColor.FromSrgbBytes(
            (byte)((rgba >> (3 * ByteBits)) & ByteMask),
            (byte)((rgba >> (2 * ByteBits)) & ByteMask),
            (byte)((rgba >> ByteBits) & ByteMask),
            (byte)(rgba & ByteMask));
    }

    private static ColorConvertColor FromArgb(int argb)
    {
        return ColorConvertColor.FromSrgbBytes(
            (byte)((argb >> (2 * ByteBits)) & ByteMask),
            (byte)((argb >> ByteBits) & ByteMask),
            (byte)(argb & ByteMask),
            (byte)((argb >> (3 * ByteBits)) & ByteMask));
    }
}
