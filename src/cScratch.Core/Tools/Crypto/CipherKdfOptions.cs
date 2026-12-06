namespace cScratch.Core.Tools.Crypto;

/// <summary>Passphrase-to-key settings; decryption must use exactly the values used for encryption.</summary>
public sealed record CipherKdfOptions
{
    public const int DefaultPbkdf2Iterations = 600_000;

    // scrypt N = 2^15 with r = 8 uses 32 MiB, the common interactive-login setting.
    public const int DefaultScryptCost = 32_768;
    public const int DefaultScryptBlockSize = 8;
    public const int DefaultScryptParallelism = 1;

    // Argon2id with 19 MiB, 2 passes and 1 lane follows the OWASP password storage baseline.
    public const int DefaultArgon2Iterations = 2;
    public const int DefaultArgon2MemoryKiB = 19_456;
    public const int DefaultArgon2Parallelism = 1;

    public const int DefaultSaltSizeBytes = 16;

    public CipherKdf Function { get; init; } = CipherKdf.Pbkdf2Sha256;

    public int Pbkdf2Iterations { get; init; } = DefaultPbkdf2Iterations;

    /// <summary>The scrypt CPU/memory cost N, a power of two.</summary>
    public int ScryptCost { get; init; } = DefaultScryptCost;

    public int ScryptBlockSize { get; init; } = DefaultScryptBlockSize;

    public int ScryptParallelism { get; init; } = DefaultScryptParallelism;

    public int Argon2Iterations { get; init; } = DefaultArgon2Iterations;

    public int Argon2MemoryKiB { get; init; } = DefaultArgon2MemoryKiB;

    public int Argon2Parallelism { get; init; } = DefaultArgon2Parallelism;

    /// <summary>Length of the random salt generated on encrypt and read back from the envelope on decrypt.</summary>
    public int SaltSizeBytes { get; init; } = DefaultSaltSizeBytes;
}
