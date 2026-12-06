using System.Diagnostics;
using cScratch.Core.Editing;
using Xunit.Abstractions;

namespace cScratch.Tests.Editing;

/// <summary>Coarse timing guards for the document model and layout on a 1 MB text and on a single line of 100 000 characters.</summary>
public sealed class EditLargeDocumentTests
{
    private const int LineCount = 25_000;
    private const int LongLineLength = 100_000;
    private const int TypedCharacters = 2_000;
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(3);

    private readonly ITestOutputHelper output;

    public EditLargeDocumentTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    public void Typing_IntoAOneMegabyteDocument_StaysFast()
    {
        EditDocument document = CreateDocument(string.Join("\n", Enumerable.Repeat("0123456789 0123456789 0123456789 abc", LineCount)));
        EditFakeMeasurer measurer = new();
        EditLayoutMap map = new(document, measurer, new EditLayoutOptions(400, 4, false));
        int position = document.Length / 2;

        Stopwatch watch = Stopwatch.StartNew();
        for (int index = 0; index < TypedCharacters; index++)
        {
            document.RecordTyped(new EditChange(position + index, string.Empty, "x"), EditSelection.Caret(position + index + 1));
            map.GetLayout(document.Lines.GetLineOfPosition(position + index));
        }

        watch.Stop();
        output.WriteLine($"{TypedCharacters} keystrokes into {document.Length} characters with layout: {watch.ElapsedMilliseconds} ms");

        Assert.True(watch.Elapsed < Budget, $"Typing took {watch.Elapsed}.");
        Assert.Equal(1, document.Lines.GetLineOfPosition(0) + 1);
        Assert.Equal(LineCount, document.Lines.LineCount);
    }

    [Fact]
    public void ReplacingEveryLine_InAOneMegabyteDocument_StaysFast()
    {
        string text = string.Join("\n", Enumerable.Repeat("0123456789 0123456789 0123456789 abc", LineCount));
        EditDocument document = CreateDocument(text);
        List<EditChange> changes = [];
        for (int line = 0; line < LineCount; line++)
        {
            changes.Add(new EditChange(document.Lines.GetLineStart(line), "0123456789", "X"));
        }

        Stopwatch watch = Stopwatch.StartNew();
        document.ApplyProgrammatic(changes, EditSelection.Caret(0));
        document.Undo();
        watch.Stop();
        output.WriteLine($"Replace {LineCount} lines and undo: {watch.ElapsedMilliseconds} ms");

        Assert.True(watch.Elapsed < Budget, $"Replacing took {watch.Elapsed}.");
        Assert.Equal(text, document.GetText());
    }

    [Fact]
    public void LayingOut_ASingleLineOf100kCharacters_StaysFast()
    {
        EditDocument document = CreateDocument(string.Concat(Enumerable.Repeat("word ", LongLineLength / 5)));
        EditFakeMeasurer measurer = new();
        EditLayoutMap map = new(document, measurer, new EditLayoutOptions(800, 4, false));

        Stopwatch watch = Stopwatch.StartNew();
        EditParagraphLayout layout = map.GetLayout(0);
        EditHitResult hit = map.HitTest(400, layout.Height - 1);
        EditLayoutPoint point = map.GetPoint(hit.Position, false);
        watch.Stop();
        output.WriteLine($"Layout of {LongLineLength} characters into {layout.RowCount} rows: {watch.ElapsedMilliseconds} ms");

        Assert.True(watch.Elapsed < Budget, $"Layout took {watch.Elapsed}.");
        Assert.True(layout.RowCount > 100);
        Assert.Equal(layout.RowCount - 1, point.Row);
    }

    [Fact]
    public void ScrollingTheEstimatedHeights_OfAOneMegabyteDocument_NeedsNoMeasuring()
    {
        EditDocument document = CreateDocument(string.Join("\n", Enumerable.Repeat("0123456789 0123456789 0123456789 abc", LineCount)));
        EditFakeMeasurer measurer = new();
        EditLayoutMap map = new(document, measurer, new EditLayoutOptions(400, 4, false));

        Stopwatch watch = Stopwatch.StartNew();
        for (int step = 0; step < 10_000; step++)
        {
            int paragraph = map.FindParagraphAt(map.TotalHeight * step / 10_000);
            map.GetParagraphTop(paragraph);
        }

        watch.Stop();

        Assert.Equal(0, measurer.MeasureCalls);
        Assert.True(watch.Elapsed < Budget, $"Lookups took {watch.Elapsed}.");
    }

    private static EditDocument CreateDocument(string text)
    {
        EditDocument document = new(new EditHistory(EditHistoryOptions.Default, TimeProvider.System));
        document.Reset(text);
        return document;
    }
}
