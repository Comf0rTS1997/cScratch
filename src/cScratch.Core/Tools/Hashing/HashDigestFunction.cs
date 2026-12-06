using Org.BouncyCastle.Crypto;

namespace cScratch.Core.Tools.Hashing;

internal sealed class HashDigestFunction : IHashFunction
{
    private readonly IDigest digest;

    public HashDigestFunction(IDigest digest)
    {
        this.digest = digest;
    }

    public void Append(ReadOnlySpan<byte> data)
    {
        digest.BlockUpdate(data);
    }

    public byte[] Finish()
    {
        byte[] output = new byte[digest.GetDigestSize()];
        digest.DoFinal(output);
        return output;
    }
}
