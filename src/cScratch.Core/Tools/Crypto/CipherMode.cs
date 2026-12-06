namespace cScratch.Core.Tools.Crypto;

/// <summary>Block cipher modes of operation; None applies to every cipher that is not a block cipher.</summary>
public enum CipherMode
{
    None,
    Ecb,
    Cbc,
    Cfb,
    Ofb,
    Ctr,
    Cts,
    Gcm,
    Ccm,
    Eax,
    Ocb,
    GcmSiv,
}
