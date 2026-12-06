using Org.BouncyCastle.Crypto;

namespace cScratch.Core.Tools.Hashing;

/// <summary>Catalog entry describing a hash algorithm's output size, HMAC support and security status.</summary>
public sealed class HashDescriptor
{
    private readonly Func<int, IHashFunction> createFunction;
    private readonly Func<IDigest>? createHmacDigest;

    internal HashDescriptor(string id, string displayName, HashFamily family, int outputBits, HashTraits traits, Func<int, IHashFunction> createFunction, Func<IDigest>? createHmacDigest)
    {
        Id = id;
        DisplayName = displayName;
        Family = family;
        OutputBits = outputBits;
        IsCryptographic = traits.HasFlag(HashTraits.Cryptographic);
        IsBroken = traits.HasFlag(HashTraits.Broken);
        IsExtendableOutput = traits.HasFlag(HashTraits.ExtendableOutput);
        this.createFunction = createFunction;
        this.createHmacDigest = createHmacDigest;
    }

    public string Id { get; }

    public string DisplayName { get; }

    public HashFamily Family { get; }

    /// <summary>Output length in bits; the default length for extendable-output functions.</summary>
    public int OutputBits { get; }

    public bool IsCryptographic { get; }

    /// <summary>True when practical collision attacks exist, so the UI can warn.</summary>
    public bool IsBroken { get; }

    /// <summary>True for XOFs such as SHAKE and BLAKE3, whose output length the user may choose.</summary>
    public bool IsExtendableOutput { get; }

    public bool SupportsHmac => createHmacDigest is not null;

    internal IHashFunction CreateFunction(int outputBytes)
    {
        return createFunction(outputBytes);
    }

    internal IDigest CreateHmacDigest()
    {
        return createHmacDigest?.Invoke() ?? throw new InvalidOperationException($"Hash '{Id}' does not support HMAC.");
    }
}
