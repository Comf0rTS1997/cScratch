using System.Globalization;
using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditInvisibleClassifierTests
{
    private const int MaxCodePoint = 0x10FFFF;
    private const int FirstSurrogate = 0xD800;
    private const int LastSurrogate = 0xDFFF;
    private const int MinimumFormatCharacterCount = 100;

    public static TheoryData<int> UnusualSpaces()
    {
        TheoryData<int> data = new() { 0x00A0, 0x1680, 0x202F, 0x205F, 0x3000 };
        AddRange(data, 0x2000, 0x200A);
        return data;
    }

    public static TheoryData<int> RequiredInvisibles()
    {
        TheoryData<int> data = new() { 0x00AD, 0x034F, 0x061C, 0x180E, 0x2028, 0x2029, 0xFEFF };
        AddRange(data, 0x200B, 0x200F);
        AddRange(data, 0x202A, 0x202E);
        AddRange(data, 0x2060, 0x2064);
        AddRange(data, 0x2066, 0x2069);
        return data;
    }

    public static TheoryData<int> VariationSelectors()
    {
        TheoryData<int> data = new();
        AddRange(data, 0x180B, 0x180D);
        AddRange(data, 0xFE00, 0xFE0F);
        AddRange(data, 0xE0100, 0xE01EF);
        return data;
    }

    [Fact]
    public void Classify_Space_IsSpace()
    {
        Assert.Equal(EditInvisibleKind.Space, EditInvisibleClassifier.Classify(' '));
    }

    [Fact]
    public void Classify_Tab_IsTab()
    {
        Assert.Equal(EditInvisibleKind.Tab, EditInvisibleClassifier.Classify('\t'));
    }

    [Theory]
    [MemberData(nameof(UnusualSpaces))]
    public void Classify_UnusualSpaces_AreUnusualSpaces(int codePoint)
    {
        Assert.Equal(EditInvisibleKind.UnusualSpace, EditInvisibleClassifier.Classify(codePoint));
    }

    [Theory]
    [MemberData(nameof(RequiredInvisibles))]
    public void Classify_ListedInvisibleCharacters_AreInvisible(int codePoint)
    {
        Assert.Equal(EditInvisibleKind.Invisible, EditInvisibleClassifier.Classify(codePoint));
    }

    [Theory]
    [MemberData(nameof(VariationSelectors))]
    public void Classify_VariationSelectors_AreInvisible(int codePoint)
    {
        Assert.Equal(EditInvisibleKind.Invisible, EditInvisibleClassifier.Classify(codePoint));
    }

    [Fact]
    public void Classify_EveryFormatCharacter_IsInvisible()
    {
        int checkedCount = 0;
        for (int codePoint = 0; codePoint <= MaxCodePoint; codePoint++)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(codePoint) != UnicodeCategory.Format)
            {
                continue;
            }

            Assert.True(EditInvisibleClassifier.Classify(codePoint) == EditInvisibleKind.Invisible, $"U+{codePoint:X4} is a format character.");
            checkedCount++;
        }

        Assert.True(checkedCount > MinimumFormatCharacterCount);
    }

    [Theory]
    [InlineData(0x61)]
    [InlineData(0x5A)]
    [InlineData(0x35)]
    [InlineData(0x2E)]
    [InlineData(0x0A)]
    [InlineData(0x0D)]
    [InlineData(0x00E9)]
    [InlineData(0x4E2D)]
    [InlineData(0x0301)]
    [InlineData(0xFFFC)]
    public void Classify_OrdinaryCodePoints_AreNotMarked(int codePoint)
    {
        Assert.Equal(EditInvisibleKind.None, EditInvisibleClassifier.Classify(codePoint));
    }

    [Theory]
    [InlineData(0x1F600)]
    [InlineData(0x1F468)]
    [InlineData(0x2764)]
    [InlineData(0x20E3)]
    [InlineData(0x2065)]
    public void Classify_EmojiAndUnassignedCodePoints_AreNotMarked(int codePoint)
    {
        Assert.Equal(EditInvisibleKind.None, EditInvisibleClassifier.Classify(codePoint));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(MaxCodePoint + 1)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void Classify_OutsideTheUnicodeRange_IsNotMarked(int codePoint)
    {
        Assert.Equal(EditInvisibleKind.None, EditInvisibleClassifier.Classify(codePoint));
    }

    [Fact]
    public void Classify_Surrogates_AreNotMarked()
    {
        for (int codePoint = FirstSurrogate; codePoint <= LastSurrogate; codePoint++)
        {
            Assert.Equal(EditInvisibleKind.None, EditInvisibleClassifier.Classify(codePoint));
        }
    }

    [Fact]
    public void Classify_NoBreakSpaceAndSpace_AreMarkedDifferently()
    {
        Assert.NotEqual(EditInvisibleClassifier.Classify(0x20), EditInvisibleClassifier.Classify(0x00A0));
    }

    private static void AddRange(TheoryData<int> data, int first, int last)
    {
        for (int codePoint = first; codePoint <= last; codePoint++)
        {
            data.Add(codePoint);
        }
    }
}
