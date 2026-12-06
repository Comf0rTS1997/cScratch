namespace cScratch.Core.Tools.Crypto;

/// <summary>A freshly generated RSA key pair as SubjectPublicKeyInfo and PKCS#8 PEM text.</summary>
public sealed record CipherRsaKeyPair(string PublicKeyPem, string PrivateKeyPem);
