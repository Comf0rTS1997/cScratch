using System.Globalization;
using System.Text;
using cScratch.Core.Editing;

namespace cScratch.Tests.Editing;

public sealed class EditLargeTextTests
{
    private const int CsvLineCount = 300_000;
    private const int MinimumCsvLength = 18_000_000;
    private const int BurstCount = 10;
    private const int KeystrokesPerBurst = 3;
    private const long EditBudgetCharacters = 1_000;
    private const char TypedCharacter = 'x';

    private static readonly Lazy<string> largeCsv = new(BuildCsv);
    private static readonly TimeSpan pauseBetweenBursts = TimeSpan.FromSeconds(5);

    [Fact]
    public void Typing_InTwentyMegabyteCsv_StoresOnlyTheEdits()
    {
        string original = largeCsv.Value;
        EditTestTimeProvider clock = new();
        EditHistoryDriver driver = new(new EditHistory(EditHistoryOptions.Default, clock), original);

        for (int burst = 0; burst < BurstCount; burst++)
        {
            clock.Advance(pauseBetweenBursts);
            TypeBurst(driver, (int)((long)original.Length * burst / BurstCount));
        }

        Assert.True(original.Length >= MinimumCsvLength);
        Assert.Equal(BurstCount, driver.History.UndoCount);
        Assert.InRange(driver.History.StoredCharacters, BurstCount * KeystrokesPerBurst, EditBudgetCharacters);
        for (int burst = 0; burst < BurstCount; burst++)
        {
            driver.Undo();
        }

        Assert.False(driver.History.CanUndo);
        Assert.Equal(original, driver.Text);
    }

    [Fact]
    public void WholeDocumentTransforms_OfTwentyMegabyteCsv_StayWithinCharacterCap()
    {
        string original = largeCsv.Value;
        EditHistoryDriver driver = new(new EditHistory(EditHistoryOptions.Default, new EditTestTimeProvider()), original);

        driver.Replace(original.ToUpperInvariant(), EditSelection.Caret(0));
        driver.Replace(original.Replace(',', ';'), EditSelection.Caret(0));

        Assert.InRange(driver.History.StoredCharacters, original.Length, EditHistoryOptions.DefaultMaxTotalCharacters);
        Assert.Equal(1, driver.History.UndoCount);
        driver.Undo();
        Assert.Equal(original.ToUpperInvariant(), driver.Text);
    }

    private static void TypeBurst(EditHistoryDriver driver, int position)
    {
        driver.History.UpdateSelection(EditSelection.Caret(position));
        for (int keystroke = 0; keystroke < KeystrokesPerBurst; keystroke++)
        {
            int caret = position + keystroke;
            driver.Type(driver.Text.Insert(caret, TypedCharacter.ToString()), caret + 1);
        }
    }

    private static string BuildCsv()
    {
        StringBuilder builder = new();
        builder.Append("id,customer,amount,date,note,active\n");
        for (int row = 1; row <= CsvLineCount; row++)
        {
            builder.Append(CultureInfo.InvariantCulture, $"{row},customer-{row:D6},{row * 0.37:F2},2024-{(row % 12) + 1:D2}-{(row % 28) + 1:D2},\"note {row % 997}, ok\",{row % 2 == 0}\n");
        }

        return builder.ToString();
    }
}
