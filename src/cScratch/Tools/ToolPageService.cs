using cScratch.Core.Tools.ByteText;
using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.UnicodeEscapes;
using cScratch.Workbench;

namespace cScratch.Tools;

public sealed class ToolPageService : IToolPageService
{
    private readonly IWorkbenchService workbench;
    private readonly Lazy<CodeGeneratorPage> codeGeneratorPage;
    private readonly Lazy<CipherPage> encryptPage;
    private readonly Lazy<CipherPage> decryptPage;
    private readonly Lazy<HashPage> hashPage;
    private readonly IReadOnlyDictionary<ByteTextDirection, Lazy<ByteTextPage>> byteTextPages;
    private readonly IReadOnlyDictionary<UnicodeEscapeDirection, Lazy<UnicodeEscapePage>> unicodeEscapePages;
    private readonly Lazy<ColorConvertPage> colorConvertPage;
    private readonly Lazy<ColorPickPage> colorPickPage;

    public ToolPageService(
        IWorkbenchService workbench,
        Func<CodeGeneratorPage> createCodeGeneratorPage,
        Func<CipherDirection, CipherPage> createCipherPage,
        Func<HashPage> createHashPage,
        Func<ByteTextDirection, ByteTextPage> createByteTextPage,
        Func<UnicodeEscapeDirection, UnicodeEscapePage> createUnicodeEscapePage,
        Func<ColorConvertPage> createColorConvertPage,
        Func<ColorPickPage> createColorPickPage)
    {
        this.workbench = workbench;
        codeGeneratorPage = new Lazy<CodeGeneratorPage>(createCodeGeneratorPage, LazyThreadSafetyMode.PublicationOnly);
        encryptPage = new Lazy<CipherPage>(() => createCipherPage(CipherDirection.Encrypt), LazyThreadSafetyMode.PublicationOnly);
        decryptPage = new Lazy<CipherPage>(() => createCipherPage(CipherDirection.Decrypt), LazyThreadSafetyMode.PublicationOnly);
        hashPage = new Lazy<HashPage>(createHashPage, LazyThreadSafetyMode.PublicationOnly);
        byteTextPages = Enum.GetValues<ByteTextDirection>().ToDictionary(
            direction => direction,
            direction => new Lazy<ByteTextPage>(() => createByteTextPage(direction), LazyThreadSafetyMode.PublicationOnly));
        unicodeEscapePages = Enum.GetValues<UnicodeEscapeDirection>().ToDictionary(
            direction => direction,
            direction => new Lazy<UnicodeEscapePage>(() => createUnicodeEscapePage(direction), LazyThreadSafetyMode.PublicationOnly));
        colorConvertPage = new Lazy<ColorConvertPage>(createColorConvertPage, LazyThreadSafetyMode.PublicationOnly);
        colorPickPage = new Lazy<ColorPickPage>(createColorPickPage, LazyThreadSafetyMode.PublicationOnly);
    }

    public void ShowCodeGenerator()
    {
        workbench.Show(codeGeneratorPage.Value);
    }

    public void ShowCipher(CipherDirection direction)
    {
        workbench.Show(GetCipherPage(direction));
    }

    public void ShowHash()
    {
        workbench.Show(hashPage.Value);
    }

    public void ShowByteText(ByteTextDirection direction)
    {
        workbench.Show(byteTextPages[direction].Value);
    }

    public void ShowUnicodeEscapes(UnicodeEscapeDirection direction)
    {
        workbench.Show(unicodeEscapePages[direction].Value);
    }

    public void ShowColorConverter()
    {
        workbench.Show(colorConvertPage.Value);
    }

    public void ShowColorPicker()
    {
        workbench.Show(colorPickPage.Value);
    }

    private CipherPage GetCipherPage(CipherDirection direction)
    {
        return direction switch
        {
            CipherDirection.Encrypt => encryptPage.Value,
            CipherDirection.Decrypt => decryptPage.Value,
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown cipher direction.")
        };
    }
}
