using Org.BouncyCastle.Crypto;

namespace cScratch.Core.Tools.Hashing;

internal sealed class HashMacFunction : IHashFunction
{
    private readonly IMac mac;

    public HashMacFunction(IMac mac)
    {
        this.mac = mac;
    }

    public void Append(ReadOnlySpan<byte> data)
    {
        mac.BlockUpdate(data);
    }

    public byte[] Finish()
    {
        byte[] output = new byte[mac.GetMacSize()];
        mac.DoFinal(output);
        return output;
    }
}
