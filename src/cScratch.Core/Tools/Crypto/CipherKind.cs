namespace cScratch.Core.Tools.Crypto;

/// <summary>Broad cipher families, which decide the dialog fields and how the input is processed.</summary>
public enum CipherKind
{
    Block,
    Stream,
    Aead,
    Asymmetric,
    Classical,
}
