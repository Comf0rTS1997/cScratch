namespace cScratch.Core.Tools.Crypto;

/// <summary>Whether a symmetric key is derived from a passphrase or given directly as bytes.</summary>
public enum CipherKeySource
{
    Passphrase,
    RawKey,
}
