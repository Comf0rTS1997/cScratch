using System.IO.Hashing;

namespace cScratch.Core.Tools.Hashing;

/// <summary>Non-cryptographic checksum whose numeric value is rendered big-endian, the way checksums are usually printed.</summary>
internal sealed class HashChecksumFunction<T> : IHashFunction
    where T : NonCryptographicHashAlgorithm
{
    private readonly T algorithm;
    private readonly Func<T, byte[]> finish;

    public HashChecksumFunction(T algorithm, Func<T, byte[]> finish)
    {
        this.algorithm = algorithm;
        this.finish = finish;
    }

    public void Append(ReadOnlySpan<byte> data)
    {
        algorithm.Append(data);
    }

    public byte[] Finish()
    {
        return finish(algorithm);
    }
}
