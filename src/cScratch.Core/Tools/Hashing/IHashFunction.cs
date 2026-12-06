namespace cScratch.Core.Tools.Hashing;

/// <summary>Incremental hash so large inputs can be fed in chunks and cancelled between them.</summary>
internal interface IHashFunction
{
    void Append(ReadOnlySpan<byte> data);

    byte[] Finish();
}
