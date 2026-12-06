using System.Text;
using cScratch.Core.Tools.Encodings;
using cScratch.Core.Tools.UnicodeEscapes;

namespace cScratch.Tests.Tools.UnicodeEscapes;

public sealed class UnicodeEscapeRoundTripTests
{
    private const int HexRadix = 16;
    private const int MaxCssHexDigits = 6;
    private const int LargeRepeatCount = 2_000;

    private static readonly string allScalarValues = UnicodeEscapeTestHost.AllScalarValues();

    private static readonly string[] samples =
    [
        string.Empty,
        " ",
        "  ",
        "Hello, World!",
        "A\U000000E9\U000020AC\U0001F600\U000065E5\U0000672C line\r\nbreak\ttab",
        "caf\U000000E9 \U000000E9 \U000000E9 na\U000000EFve",
        "\U000000E9abc \U000000E9ABC \U000000E9f",
        "\U000000E9 a",
        "a\U000000E9  b",
        "   \U000000E9   \U000000E9  ",
        "e\U00000301 a\U0000030A \U00001E9B\U00000323",
        "\U0001F468\U0000200D\U0001F469\U0000200D\U0001F467\U0000200D\U0001F466",
        "\U00002764\U0000FE0F \U0000263A\U0000FE0E \U0001F44D\U0001F3FD",
        "\U0001F1E9\U0001F1EA \U0001F1EF\U0001F1F5",
        "\U00020BB7\U0002F800\U0001D11E",
        "\U000E0067\U000E0062\U000E007F",
        "\U000F0000\U0010FFFF\U0000E000",
        "\U0000FFFE\U0000FFFF\U0000FDD0\U00000378",
        "\0\U00000001\U0000001F\U0000007F\U00000080\U0000009F",
        "\U0000FEFF\U0000200B\U00002028\U00002029\U00000085\U000000A0\U00003000",
        "\U000005E9\U000005DC\U000005D5\U000005DD \U00000645\U00000631\U0000062D\U00000628\U00000627",
        "\U0000D55C\U00001100\U00001161\U000011A8",
        "a b\tc\nd",
        "abcdef\U000000E9ABCDEF123\U000000E9",
    ];

    public static TheoryData<UnicodeEscapeFormat, bool, bool> DecodableOptions()
    {
        TheoryData<UnicodeEscapeFormat, bool, bool> data = new();
        foreach (UnicodeEscapeFormat format in UnicodeEscapeTestHost.DecodableFormats)
        {
            foreach (bool separateWithSpaces in new[] { true, false })
            {
                foreach (bool onlyNonAscii in new[] { true, false })
                {
                    data.Add(format, separateWithSpaces, onlyNonAscii);
                }
            }
        }

        return data;
    }

    public static TheoryData<UnicodeEscapeFormat> DecodableFormatData()
    {
        TheoryData<UnicodeEscapeFormat> data = new();
        foreach (UnicodeEscapeFormat format in UnicodeEscapeTestHost.DecodableFormats)
        {
            data.Add(format);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(DecodableOptions))]
    public void RoundTrip_RestoresEverySampleText(UnicodeEscapeFormat format, bool separateWithSpaces, bool onlyNonAscii)
    {
        foreach (string sample in samples)
        {
            string escapes = UnicodeEscapeTestHost.Encode(sample, format, separateWithSpaces, onlyNonAscii);

            Assert.Equal(sample, UnicodeEscapeTestHost.Decode(escapes));
        }
    }

    [Theory]
    [MemberData(nameof(DecodableFormatData))]
    public void RoundTrip_EveryUnicodeScalarValue_SurvivesInEveryDecodableFormat(UnicodeEscapeFormat format)
    {
        foreach (bool separateWithSpaces in new[] { true, false })
        {
            string escapes = UnicodeEscapeTestHost.Encode(allScalarValues, format, separateWithSpaces, false);

            Assert.True(allScalarValues == UnicodeEscapeTestHost.Decode(escapes));
        }
    }

    [Theory]
    [MemberData(nameof(DecodableFormatData))]
    public void RoundTrip_EveryUnicodeScalarValue_SurvivesWhenPrintableAsciiIsKept(UnicodeEscapeFormat format)
    {
        string escapes = UnicodeEscapeTestHost.Encode(allScalarValues, format, true, true);

        Assert.True(allScalarValues == UnicodeEscapeTestHost.Decode(escapes));
    }

    [Theory]
    [MemberData(nameof(DecodableFormatData))]
    public void RoundTrip_LargeInput_IsConvertedInOnePass(UnicodeEscapeFormat format)
    {
        string text = string.Concat(Enumerable.Repeat(string.Concat(samples), LargeRepeatCount));

        string escapes = UnicodeEscapeTestHost.Encode(text, format);

        Assert.True(text == UnicodeEscapeTestHost.Decode(escapes));
    }

    [Fact]
    public void ToEscapes_EveryUnicodeScalarValue_WritesOneEscapePerCharacter()
    {
        string escapes = UnicodeEscapeTestHost.Encode(allScalarValues, UnicodeEscapeFormat.UnicodeNotation, false, false);

        int escapeCount = 0;
        int index = 0;
        while ((index = escapes.IndexOf("U+", index, StringComparison.Ordinal)) >= 0)
        {
            escapeCount++;
            index += 2;
        }

        Assert.Equal(allScalarValues.EnumerateRunes().Count(), escapeCount);
    }

    [Fact]
    public void ToEscapes_LoneSurrogate_IsWrittenButTheReaderRefusesToTurnItBackIntoText()
    {
        string escapes = UnicodeEscapeTestHost.Encode("a\ud800", UnicodeEscapeFormat.UnicodeNotation);

        Assert.Equal("U+0061 U+D800", escapes);
        Assert.Throws<ToolEncodingException>(() => UnicodeEscapeTestHost.Decode(escapes));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void CssEscapes_ReadBackByCssRules_RestoreTheText(bool separateWithSpaces, bool onlyNonAscii)
    {
        // A backslash kept as plain text would start a CSS escape, so it is left out of this check.
        string text = allScalarValues.Replace("\\", string.Empty, StringComparison.Ordinal);

        string escapes = UnicodeEscapeTestHost.Encode(text, UnicodeEscapeFormat.CssEscape, separateWithSpaces, onlyNonAscii);

        Assert.True(text == UnescapeCss(escapes));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CssEscapes_SpacesAndHexLookingTextAfterEscapes_ReadBackByCssRules(bool separateWithSpaces)
    {
        string text = "\U000000E9a \U000000E9  \U000000E9b\U000000E9z \U000000E9\U000000E9 \U0001F600f";

        string escapes = UnicodeEscapeTestHost.Encode(text, UnicodeEscapeFormat.CssEscape, separateWithSpaces, true);

        Assert.Equal(text, UnescapeCss(escapes));
    }

    /// <summary>A reference reader of CSS escapes: up to six hex digits, then one optional whitespace that belongs to the escape.</summary>
    private static string UnescapeCss(string css)
    {
        StringBuilder builder = new(css.Length);
        int index = 0;
        while (index < css.Length)
        {
            if (css[index] != '\\')
            {
                builder.Append(css[index]);
                index++;
                continue;
            }

            index++;
            int start = index;
            while (index < css.Length && index - start < MaxCssHexDigits && char.IsAsciiHexDigit(css[index]))
            {
                index++;
            }

            builder.Append(new Rune(Convert.ToInt32(css[start..index], HexRadix)));
            if (index < css.Length && css[index] is ' ' or '\t' or '\n')
            {
                index++;
            }
        }

        return builder.ToString();
    }
}
