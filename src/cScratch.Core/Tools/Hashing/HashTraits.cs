namespace cScratch.Core.Tools.Hashing;

[Flags]
internal enum HashTraits
{
    None = 0,
    Cryptographic = 1 << 0,
    Broken = 1 << 1,
    ExtendableOutput = 1 << 2,
}
