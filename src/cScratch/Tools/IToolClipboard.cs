namespace cScratch.Tools;

/// <summary>Puts tool results on the Windows clipboard.</summary>
public interface IToolClipboard
{
    void SetText(string text);

    Task SetPngAsync(byte[] png);
}
