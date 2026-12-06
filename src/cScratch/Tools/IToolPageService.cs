using cScratch.Core.Tools.ByteText;
using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.UnicodeEscapes;

namespace cScratch.Tools;

/// <summary>Opens the tool pages in the workbench, creating each page once so its settings survive switching between tools.</summary>
public interface IToolPageService
{
    void ShowCodeGenerator();

    /// <summary>Opens the encrypt page or the decrypt page, which keep separate settings.</summary>
    void ShowCipher(CipherDirection direction);

    void ShowHash();

    /// <summary>Opens the page that converts in the direction, one page per direction.</summary>
    void ShowByteText(ByteTextDirection direction);

    /// <summary>Opens the page that converts in the direction, one page per direction.</summary>
    void ShowUnicodeEscapes(UnicodeEscapeDirection direction);

    void ShowColorConverter();

    void ShowColorPicker();
}
