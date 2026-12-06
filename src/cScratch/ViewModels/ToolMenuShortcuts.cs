using cScratch.Core.Settings;
using cScratch.Tools;

namespace cScratch.ViewModels;

/// <summary>The shortcut of each native tool; a tool without an entry has none.</summary>
public static class ToolMenuShortcuts
{
    private const AppKeyModifiers ControlShift = AppKeyModifiers.Control | AppKeyModifiers.Shift;

    private static readonly AppKeyChord generateCode = new(ControlShift, "Q");
    private static readonly AppKeyChord encryptText = new(ControlShift, "E");
    private static readonly AppKeyChord decryptText = new(ControlShift, "Y");
    private static readonly AppKeyChord calculateHash = new(ControlShift, "H");
    private static readonly AppKeyChord compareSelections = new(ControlShift, "C");

    public static AppKeyChord? For(ToolKind kind)
    {
        return kind switch
        {
            ToolKind.GenerateCode => generateCode,
            ToolKind.EncryptText => encryptText,
            ToolKind.DecryptText => decryptText,
            ToolKind.CalculateHash => calculateHash,
            ToolKind.CompareSelections => compareSelections,
            _ => null
        };
    }
}
