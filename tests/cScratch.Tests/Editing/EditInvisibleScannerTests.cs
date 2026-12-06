using System.Diagnostics;
using System.Text;
using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditInvisibleScannerTests
{
    private const int Unlimited = int.MaxValue;
    private const int ZeroWidthSpace = 0x200B;
    private const int ZeroWidthNonJoiner = 0x200C;
    private const int ZeroWidthJoiner = 0x200D;
    private const int NoBreakSpace = 0x00A0;
    private const int TabCharacter = 0x09;
    private const int VariationSelector16 = 0xFE0F;
    private const int KeycapEnclosure = 0x20E3;
    private const int CombiningAcute = 0x0301;
    private const int ManEmoji = 0x1F468;
    private const int WomanEmoji = 0x1F469;
    private const int GirlEmoji = 0x1F467;
    private const int BoyEmoji = 0x1F466;
    private const int HeavyBlackHeart = 0x2764;
    private const int ThumbsUp = 0x1F44D;
    private const int MediumSkinTone = 0x1F3FD;
    private const int BlackFlag = 0x1F3F4;
    private const int TagCancel = 0xE007F;
    private const int LargeTextLength = 4_000_000;
    private const int LongRunLength = 100_000;
    private const int HugeTextLength = 16_000_000;
    private static readonly TimeSpan generousBudget = TimeSpan.FromSeconds(10);

    private static readonly int[] scotlandFlag = [BlackFlag, 0xE0067, 0xE0062, 0xE0073, 0xE0063, 0xE0074, TagCancel];

    [Fact]
    public void Scan_EmptyText_FindsNothing()
    {
        Assert.Empty(EditInvisibleScanner.Scan(string.Empty, 0, 0, Unlimited));
    }

    [Fact]
    public void Scan_EmptyRange_FindsNothing()
    {
        Assert.Empty(EditInvisibleScanner.Scan("a b c", 2, 2, Unlimited));
    }

    [Fact]
    public void Scan_RangeOutsideTheText_IsClamped()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan("a b", -10, 100, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 1, EditInvisibleKind.Space)], marks);
    }

    [Fact]
    public void Scan_RangeStartingPastTheEnd_FindsNothing()
    {
        Assert.Empty(EditInvisibleScanner.Scan("a b", 50, 60, Unlimited));
    }

    [Fact]
    public void Scan_ReversedRange_FindsNothing()
    {
        Assert.Empty(EditInvisibleScanner.Scan("a b c", 4, 1, Unlimited));
    }

    [Fact]
    public void Scan_ZeroLimit_FindsNothing()
    {
        Assert.Empty(EditInvisibleScanner.Scan("a b c", 0, 5, 0));
    }

    [Fact]
    public void Scan_NegativeLimit_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EditInvisibleScanner.Scan("a", 0, 1, -1));
    }

    [Fact]
    public void Scan_NullText_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => EditInvisibleScanner.Scan(null!, 0, 1, Unlimited));
    }

    [Fact]
    public void Scan_SpacesAndTabs_AreMarkedWithTheirPositions()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan("a \tb  ", 0, 6, Unlimited);

        Assert.Equal(
            [
                new EditInvisibleMark(1, 1, EditInvisibleKind.Space),
                new EditInvisibleMark(2, 1, EditInvisibleKind.Tab),
                new EditInvisibleMark(4, 1, EditInvisibleKind.Space),
                new EditInvisibleMark(5, 1, EditInvisibleKind.Space),
            ],
            marks);
    }

    [Fact]
    public void Scan_LineBreaksAndLetters_AreNotMarked()
    {
        Assert.Empty(EditInvisibleScanner.Scan("line\none\r\ntwo", 0, 14, Unlimited));
    }

    [Fact]
    public void Scan_NoBreakSpaceAndSpace_AreMarkedDifferently()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp('a', NoBreakSpace, ' ', 'b'), 0, 4, Unlimited);

        Assert.Equal(
            [
                new EditInvisibleMark(1, 1, EditInvisibleKind.UnusualSpace),
                new EditInvisibleMark(2, 1, EditInvisibleKind.Space),
            ],
            marks);
    }

    [Theory]
    [InlineData(0x200B)]
    [InlineData(0x200C)]
    [InlineData(0x200D)]
    [InlineData(0x200E)]
    [InlineData(0x200F)]
    [InlineData(0x2028)]
    [InlineData(0x2029)]
    [InlineData(0x202A)]
    [InlineData(0x202E)]
    [InlineData(0x2060)]
    [InlineData(0x2064)]
    [InlineData(0x2066)]
    [InlineData(0x2069)]
    [InlineData(0xFEFF)]
    [InlineData(0x00AD)]
    [InlineData(0x034F)]
    [InlineData(0x061C)]
    [InlineData(0x180E)]
    public void Scan_InvisibleCharacterBetweenLetters_IsMarked(int codePoint)
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp('a', codePoint, 'b'), 0, 3, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_InvisibleCharacterAtTheStartOfTheText_IsMarked()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp(0xFEFF, 'a'), 0, 2, Unlimited);

        Assert.Equal([new EditInvisibleMark(0, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_OtherFormatCharacter_IsMarked()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp('a', 0x0600, 'b'), 0, 3, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_SupplementaryFormatCharacter_ReportsBothUtf16Units()
    {
        string text = Cp('x', 0xE0001, 'y', 0xE0100, ' ');

        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited);

        Assert.Equal(
            [
                new EditInvisibleMark(1, 2, EditInvisibleKind.Invisible),
                new EditInvisibleMark(4, 2, EditInvisibleKind.Invisible),
                new EditInvisibleMark(6, 1, EditInvisibleKind.Space),
            ],
            marks);
    }

    [Fact]
    public void Scan_PositionsAfterASurrogatePair_CountUtf16Units()
    {
        string text = Cp(ManEmoji, ' ', ManEmoji, ZeroWidthSpace);

        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited);

        Assert.Equal(
            [
                new EditInvisibleMark(2, 1, EditInvisibleKind.Space),
                new EditInvisibleMark(5, 1, EditInvisibleKind.Invisible),
            ],
            marks);
    }

    [Fact]
    public void Scan_LoneSurrogates_AreNotMarked()
    {
        Assert.Empty(EditInvisibleScanner.Scan("a\uD800b\uDC00c", 0, 5, Unlimited));
    }

    [Fact]
    public void Scan_FamilyEmojiSequence_IsNotMarked()
    {
        string family = Cp(ManEmoji, ZeroWidthJoiner, WomanEmoji, ZeroWidthJoiner, GirlEmoji, ZeroWidthJoiner, BoyEmoji);

        Assert.Empty(EditInvisibleScanner.Scan(family, 0, family.Length, Unlimited));
    }

    [Fact]
    public void Scan_EmojiWithVariationSelector_IsNotMarked()
    {
        string heart = Cp(HeavyBlackHeart, VariationSelector16);

        Assert.Empty(EditInvisibleScanner.Scan(heart, 0, heart.Length, Unlimited));
    }

    [Fact]
    public void Scan_EmojiWithSkinToneAndJoinedSign_IsNotMarked()
    {
        string text = Cp(ThumbsUp, MediumSkinTone, ZeroWidthJoiner, HeavyBlackHeart, VariationSelector16);

        Assert.Empty(EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited));
    }

    [Fact]
    public void Scan_KeycapSequence_IsNotMarked()
    {
        string keycap = Cp('1', VariationSelector16, KeycapEnclosure);

        Assert.Empty(EditInvisibleScanner.Scan(keycap, 0, keycap.Length, Unlimited));
    }

    [Fact]
    public void Scan_TagFlagSequence_IsNotMarked()
    {
        string flag = Cp(scotlandFlag);

        Assert.Empty(EditInvisibleScanner.Scan(flag, 0, flag.Length, Unlimited));
    }

    [Fact]
    public void Scan_EmojiInsideText_KeepsTheSpacesAroundItMarked()
    {
        string text = Cp('a', ' ', ManEmoji, ZeroWidthJoiner, WomanEmoji, ' ', 'b');

        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited);

        Assert.Equal(
            [
                new EditInvisibleMark(1, 1, EditInvisibleKind.Space),
                new EditInvisibleMark(7, 1, EditInvisibleKind.Space),
            ],
            marks);
    }

    [Fact]
    public void Scan_LoneJoiner_IsMarked()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp(ZeroWidthJoiner), 0, 1, Unlimited);

        Assert.Equal([new EditInvisibleMark(0, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_JoinerBetweenOrdinaryLetters_IsMarked()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp('a', ZeroWidthJoiner, 'b'), 0, 3, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_NonJoinerBetweenLetters_IsMarked()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp('a', ZeroWidthNonJoiner, 'b'), 0, 3, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_LoneVariationSelector_IsMarked()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp(VariationSelector16), 0, 1, Unlimited);

        Assert.Equal([new EditInvisibleMark(0, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_VariationSelectorAfterALetter_IsMarked()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp('a', VariationSelector16, 'b'), 0, 3, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_IdeographicVariationSequence_IsNotMarked()
    {
        string text = Cp(0x908A, 0xE0100);

        Assert.Empty(EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited));
    }

    [Fact]
    public void Scan_JoinerBetweenAnEmojiAndALetter_IsNotMarkedBecauseTheEmojiOwnsIt()
    {
        string text = Cp(ManEmoji, ZeroWidthJoiner, 'a');

        Assert.Empty(EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited));
    }

    [Fact]
    public void Scan_JoinerAfterALetterBeforeAnEmoji_IsMarked()
    {
        string text = Cp('a', ZeroWidthJoiner, ManEmoji);

        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_TagCharactersWithoutAnEmoji_AreMarked()
    {
        string text = Cp('a', 0xE0067, 0xE0062);

        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited);

        Assert.Equal(
            [
                new EditInvisibleMark(1, 2, EditInvisibleKind.Invisible),
                new EditInvisibleMark(3, 2, EditInvisibleKind.Invisible),
            ],
            marks);
    }

    [Fact]
    public void Scan_WindowStartingInsideAnEmojiSequence_DoesNotMarkItsJoiners()
    {
        string family = Cp(ManEmoji, ZeroWidthJoiner, WomanEmoji, VariationSelector16);

        Assert.Empty(EditInvisibleScanner.Scan(family, 2, family.Length, Unlimited));
        Assert.Empty(EditInvisibleScanner.Scan(family, 3, family.Length, Unlimited));
        Assert.Empty(EditInvisibleScanner.Scan(family, family.Length - 1, family.Length, Unlimited));
    }

    [Fact]
    public void Scan_WindowStartingBetweenAnEmojiAndItsSelector_DoesNotMarkTheSelector()
    {
        string heart = Cp('x', HeavyBlackHeart, VariationSelector16, 'y');

        Assert.Empty(EditInvisibleScanner.Scan(heart, 2, 4, Unlimited));
    }

    [Fact]
    public void Scan_WindowStartingBetweenLetterAndItsJoiner_StillMarksTheJoiner()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(Cp('a', ZeroWidthJoiner, 'b'), 1, 3, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 1, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_WindowStartingInsideASurrogatePair_DoesNotSplitIt()
    {
        string text = Cp(0xE0001, 'a', ' ');

        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, 1, text.Length, Unlimited);

        Assert.Equal([new EditInvisibleMark(3, 1, EditInvisibleKind.Space)], marks);
    }

    [Fact]
    public void Scan_MarksBeforeTheWindowStart_AreLeftOut()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan("a b c d", 3, 7, Unlimited);

        Assert.Equal(
            [
                new EditInvisibleMark(3, 1, EditInvisibleKind.Space),
                new EditInvisibleMark(5, 1, EditInvisibleKind.Space),
            ],
            marks);
    }

    [Fact]
    public void Scan_EndIsExclusive()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan("a b c", 0, 3, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 1, EditInvisibleKind.Space)], marks);
    }

    [Fact]
    public void Scan_MarkBeginningBeforeTheEnd_IsReportedWhole()
    {
        string text = Cp('a', 0xE0001, 'b');

        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, 0, 2, Unlimited);

        Assert.Equal([new EditInvisibleMark(1, 2, EditInvisibleKind.Invisible)], marks);
    }

    [Fact]
    public void Scan_Limit_StopsAfterTheFirstMarks()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan("a b c d e", 0, 9, 2);

        Assert.Equal(
            [
                new EditInvisibleMark(1, 1, EditInvisibleKind.Space),
                new EditInvisibleMark(3, 1, EditInvisibleKind.Space),
            ],
            marks);
    }

    [Fact]
    public void Scan_LimitInsideACluster_StopsThere()
    {
        string text = Cp('a', ZeroWidthJoiner, ZeroWidthSpace, ZeroWidthSpace);

        Assert.Equal(2, EditInvisibleScanner.Scan(text, 0, text.Length, 2).Count);
    }

    [Fact]
    public void Scan_LargeText_FindsEveryMarkInLinearTime()
    {
        string unit = "word \t" + Cp(ZeroWidthSpace);
        const int unitMarks = 3;
        StringBuilder builder = new(LargeTextLength + unit.Length);
        while (builder.Length < LargeTextLength)
        {
            builder.Append(unit);
        }

        string text = builder.ToString();
        Stopwatch stopwatch = Stopwatch.StartNew();
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited);
        stopwatch.Stop();

        Assert.Equal(text.Length / unit.Length * unitMarks, marks.Count);
        Assert.True(stopwatch.Elapsed < generousBudget, $"Scanning took {stopwatch.Elapsed}.");
    }

    [Fact]
    public void Scan_LargeTextOfEmojiAndScripts_StaysLinear()
    {
        string unit = Cp(ManEmoji, ZeroWidthJoiner, WomanEmoji, ' ', 0x4E2D, 0x6587, ZeroWidthJoiner);
        StringBuilder builder = new(LargeTextLength + unit.Length);
        while (builder.Length < LargeTextLength)
        {
            builder.Append(unit);
        }

        string text = builder.ToString();
        Stopwatch stopwatch = Stopwatch.StartNew();
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, 0, text.Length, Unlimited);
        stopwatch.Stop();

        Assert.Equal(text.Length / unit.Length * 2, marks.Count);
        Assert.True(stopwatch.Elapsed < generousBudget, $"Scanning took {stopwatch.Elapsed}.");
    }

    [Fact]
    public void Scan_SmallWindowInHugeText_CostsNothingForTheRest()
    {
        string text = new(' ', HugeTextLength);
        const int windowStart = HugeTextLength / 2;
        const int windowLength = 200;

        Stopwatch stopwatch = Stopwatch.StartNew();
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.Scan(text, windowStart, windowStart + windowLength, Unlimited);
        stopwatch.Stop();

        Assert.Equal(windowLength, marks.Count);
        Assert.Equal(windowStart, marks[0].Position);
        Assert.True(stopwatch.Elapsed < generousBudget, $"Scanning took {stopwatch.Elapsed}.");
    }

    [Fact]
    public void Scan_LongRunOfCombiningMarks_IsScannedWithoutLookingBackThroughTheWholeRun()
    {
        string text = "e" + new string((char)CombiningAcute, LongRunLength) + " ";

        Assert.Empty(EditInvisibleScanner.Scan(text, LongRunLength / 2, LongRunLength / 2 + 10, Unlimited));
        Assert.Equal([new EditInvisibleMark(text.Length - 1, 1, EditInvisibleKind.Space)], EditInvisibleScanner.Scan(text, LongRunLength / 2, text.Length, Unlimited));
    }

    [Fact]
    public void ScanSlice_SliceStartingMidDocument_ReportsDocumentPositions()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.ScanSlice("a \tb ", 100, 100, 105, Unlimited);

        Assert.Equal(
            [
                new EditInvisibleMark(101, 1, EditInvisibleKind.Space),
                new EditInvisibleMark(102, 1, EditInvisibleKind.Tab),
                new EditInvisibleMark(104, 1, EditInvisibleKind.Space),
            ],
            marks);
    }

    [Fact]
    public void ScanSlice_WindowInsideTheSlice_SkipsTheMarginMarks()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.ScanSlice(" a b c ", 10, 12, 15, Unlimited);

        Assert.Equal(
            [
                new EditInvisibleMark(12, 1, EditInvisibleKind.Space),
                new EditInvisibleMark(14, 1, EditInvisibleKind.Space),
            ],
            marks);
    }

    [Fact]
    public void ScanSlice_ZeroSliceStart_MatchesScan()
    {
        string text = Cp('a', ' ', TabCharacter, 'b', NoBreakSpace, ' ', 'c');

        Assert.Equal(EditInvisibleScanner.Scan(text, 1, 6, Unlimited), EditInvisibleScanner.ScanSlice(text, 0, 1, 6, Unlimited));
    }

    [Fact]
    public void ScanSlice_WindowBeyondTheSlice_IsClamped()
    {
        IReadOnlyList<EditInvisibleMark> marks = EditInvisibleScanner.ScanSlice("a b", 20, 0, 1000, Unlimited);

        Assert.Equal([new EditInvisibleMark(21, 1, EditInvisibleKind.Space)], marks);
    }

    [Fact]
    public void ScanSlice_NegativeSliceStart_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EditInvisibleScanner.ScanSlice("a", -1, 0, 1, Unlimited));
    }

    private static string Cp(params int[] codePoints)
    {
        StringBuilder builder = new();
        foreach (int codePoint in codePoints)
        {
            builder.Append(char.ConvertFromUtf32(codePoint));
        }

        return builder.ToString();
    }
}
