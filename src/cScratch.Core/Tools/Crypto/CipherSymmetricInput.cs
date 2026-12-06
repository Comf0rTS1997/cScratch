namespace cScratch.Core.Tools.Crypto;

/// <summary>Resolved key material and mode settings for one symmetric operation.</summary>
internal sealed record CipherSymmetricInput(CipherMode Mode, CipherPadding Padding, byte[] Key, byte[] Iv, byte[] AssociatedData, int TagSizeBytes);
