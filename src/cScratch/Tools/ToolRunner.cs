using cScratch.Compare;
using cScratch.Core.Scripting;
using cScratch.Core.Tools.ByteText;
using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.UnicodeEscapes;
using cScratch.Images;
using cScratch.Services;
using cScratch.ViewModels;

namespace cScratch.Tools;

public sealed class ToolRunner : IToolRunner
{
    public const string SingleTargetMessage = ToolMessages.SingleTarget;
    public const string TextChangedMessage = ToolMessages.TextChanged;

    private readonly IToolPageService pages;
    private readonly ICompareWindowService compareWindows;
    private readonly IImageReadService imageReader;
    private readonly IEditorRunGate runGate;
    private readonly StatusBarViewModel status;

    public ToolRunner(
        IToolPageService pages,
        ICompareWindowService compareWindows,
        IImageReadService imageReader,
        IEditorRunGate runGate,
        StatusBarViewModel status)
    {
        this.pages = pages;
        this.compareWindows = compareWindows;
        this.imageReader = imageReader;
        this.runGate = runGate;
        this.status = status;
    }

    public async Task RunAsync(ToolKind kind)
    {
        if (!await runGate.TryRunAsync(() => RunExclusiveAsync(kind)))
        {
            status.Enqueue(new ScriptMessage(ScriptMessageKind.Info, EditorScriptRunner.BusyMessage));
        }
    }

    private Task RunExclusiveAsync(ToolKind kind)
    {
        return kind switch
        {
            ToolKind.GenerateCode => ShowPage(pages.ShowCodeGenerator),
            ToolKind.ReadCodes => ShowPage(imageReader.ShowFollowingSelection),
            ToolKind.EncryptText => ShowPage(() => pages.ShowCipher(CipherDirection.Encrypt)),
            ToolKind.DecryptText => ShowPage(() => pages.ShowCipher(CipherDirection.Decrypt)),
            ToolKind.CalculateHash => ShowPage(pages.ShowHash),
            ToolKind.CompareSelections => ShowPage(compareWindows.Show),
            ToolKind.TextToHexBinary => ShowPage(() => pages.ShowByteText(ByteTextDirection.TextToBytes)),
            ToolKind.HexBinaryToText => ShowPage(() => pages.ShowByteText(ByteTextDirection.BytesToText)),
            ToolKind.TextToUnicodeEscapes => ShowPage(() => pages.ShowUnicodeEscapes(UnicodeEscapeDirection.TextToEscapes)),
            ToolKind.UnicodeEscapesToText => ShowPage(() => pages.ShowUnicodeEscapes(UnicodeEscapeDirection.EscapesToText)),
            ToolKind.ConvertColor => ShowPage(pages.ShowColorConverter),
            ToolKind.PickColorFromImage => ShowPage(pages.ShowColorPicker),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown tool.")
        };
    }

    private static Task ShowPage(Action show)
    {
        show();
        return Task.CompletedTask;
    }
}
