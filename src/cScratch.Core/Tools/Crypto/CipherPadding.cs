namespace cScratch.Core.Tools.Crypto;

/// <summary>Block paddings for ECB and CBC; None requires input that is a whole number of blocks.</summary>
public enum CipherPadding
{
    None,
    Pkcs7,
    Iso10126,
    X923,
    Iso7816,
    ZeroByte,
}
