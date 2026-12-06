namespace cScratch.Core.Tools.Hashing;

/// <summary>One row of a compute-all run: the algorithm and its digest bytes.</summary>
public sealed record HashResult(HashDescriptor Descriptor, byte[] Hash);
