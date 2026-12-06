namespace cScratch.Core.Tools.Crypto;

/// <summary>How symmetric ciphertext is laid out in the output text.</summary>
public enum CipherOutputLayout
{
    /// <summary>Generated salt, then generated IV or nonce, then ciphertext and tag; explicitly supplied values are left out.</summary>
    Envelope,

    /// <summary>Ciphertext and tag only, so the salt and IV must be supplied explicitly on both sides.</summary>
    Raw,
}
