namespace cScratch.Core.Tools.Hashing;

/// <summary>Computes hashes, HMACs and checksums by catalog id; user-fixable problems surface as HashException.</summary>
public interface IHashService
{
    byte[] Compute(string algorithmId, ReadOnlySpan<byte> data);

    /// <summary>Computes an extendable-output function at a chosen length; fixed-size hashes accept only their own length.</summary>
    byte[] Compute(string algorithmId, ReadOnlySpan<byte> data, int outputBits);

    byte[] ComputeHmac(string algorithmId, ReadOnlySpan<byte> key, ReadOnlySpan<byte> data);

    /// <summary>Hashes the data with every catalog algorithm, in catalog order, in parallel for large inputs.</summary>
    IReadOnlyList<HashResult> ComputeAll(ReadOnlyMemory<byte> data, CancellationToken cancellationToken);

    /// <summary>HMACs the data with every algorithm that supports HMAC, in catalog order.</summary>
    IReadOnlyList<HashResult> ComputeAllHmac(ReadOnlyMemory<byte> key, ReadOnlyMemory<byte> data, CancellationToken cancellationToken);
}
