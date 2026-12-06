using Org.BouncyCastle.Crypto;

namespace cScratch.Core.Tools.Hashing;

/// <summary>Extendable-output function squeezed to the length the user asked for.</summary>
internal sealed class HashXofFunction : IHashFunction
{
    private readonly IXof xof;
    private readonly int outputBytes;

    public HashXofFunction(IXof xof, int outputBytes)
    {
        this.xof = xof;
        this.outputBytes = outputBytes;
    }

    public void Append(ReadOnlySpan<byte> data)
    {
        xof.BlockUpdate(data);
    }

    public byte[] Finish()
    {
        byte[] output = new byte[outputBytes];
        xof.OutputFinal(output);
        return output;
    }
}
