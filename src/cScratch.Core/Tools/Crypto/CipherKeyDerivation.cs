using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Derives symmetric keys from passphrases and checks the derivation settings.</summary>
internal static class CipherKeyDerivation
{
    public const int MinSaltBytes = 8;

    // Upper bounds keep a mistyped setting from tying up the app for minutes; each stays far above the defaults.
    public const int MaxPbkdf2Iterations = 10_000_000;
    public const int MaxScryptCost = 1 << 20;
    public const int MaxArgon2Iterations = 64;
    public const int MaxArgon2MemoryKiB = (int)(MaxWorkMemoryBytes / BytesPerKiB);

    private const int MaxSaltBytes = 64;
    private const int MinIterations = 1;
    private const int MinScryptCost = 2;
    private const int MinParallelism = 1;
    private const int MaxParallelism = 64;
    private const int ScryptBytesPerCostUnit = 128;
    private const int Argon2MinMemoryKiBPerLane = 8;
    private const long BytesPerKiB = 1024;
    private const long BytesPerMiB = 1024 * 1024;

    // Caps memory-hard settings so a typo cannot exhaust the machine.
    private const long MaxWorkMemoryBytes = 1024 * BytesPerMiB;

    public static byte[] DeriveKey(CipherKdfOptions options, string passphrase, byte[] salt, int keySizeBytes)
    {
        byte[] password = Encoding.UTF8.GetBytes(passphrase);
        try
        {
            return options.Function switch
            {
                CipherKdf.Pbkdf2Sha256 => Rfc2898DeriveBytes.Pbkdf2(password, salt, options.Pbkdf2Iterations, HashAlgorithmName.SHA256, keySizeBytes),
                CipherKdf.Pbkdf2Sha512 => Rfc2898DeriveBytes.Pbkdf2(password, salt, options.Pbkdf2Iterations, HashAlgorithmName.SHA512, keySizeBytes),
                CipherKdf.Pbkdf2Sha1 => Rfc2898DeriveBytes.Pbkdf2(password, salt, options.Pbkdf2Iterations, HashAlgorithmName.SHA1, keySizeBytes),
                CipherKdf.Scrypt => SCrypt.Generate(password, salt, options.ScryptCost, options.ScryptBlockSize, options.ScryptParallelism, keySizeBytes),
                CipherKdf.Argon2id => DeriveArgon2id(options, password, salt, keySizeBytes),
                _ => throw new ArgumentOutOfRangeException(nameof(options), options.Function, "Unknown key derivation function."),
            };
        }
        finally
        {
            CryptographicOperations.ZeroMemory(password);
        }
    }

    public static void Validate(CipherKdfOptions options, ICollection<string> problems)
    {
        if (options.SaltSizeBytes is < MinSaltBytes or > MaxSaltBytes)
        {
            problems.Add($"Salt size must be {MinSaltBytes} to {MaxSaltBytes} bytes.");
        }

        switch (options.Function)
        {
            case CipherKdf.Pbkdf2Sha256 or CipherKdf.Pbkdf2Sha512 or CipherKdf.Pbkdf2Sha1:
                RequireRange(options.Pbkdf2Iterations, MinIterations, MaxPbkdf2Iterations, "PBKDF2 iterations", problems);
                break;
            case CipherKdf.Scrypt:
                ValidateScrypt(options, problems);
                break;
            case CipherKdf.Argon2id:
                ValidateArgon2id(options, problems);
                break;
            default:
                problems.Add("Choose a key derivation function.");
                break;
        }
    }

    private static void ValidateScrypt(CipherKdfOptions options, ICollection<string> problems)
    {
        if (options.ScryptCost < MinScryptCost || options.ScryptCost > MaxScryptCost || !BitOperations.IsPow2(options.ScryptCost))
        {
            problems.Add(Format($"scrypt cost (N) must be a power of two from {MinScryptCost} to {MaxScryptCost:N0}."));
        }

        RequireAtLeast(options.ScryptBlockSize, MinIterations, "scrypt block size (r)", problems);
        RequireParallelism(options.ScryptParallelism, "scrypt parallelism (p)", problems);
        long memoryBytes = (long)ScryptBytesPerCostUnit * options.ScryptCost * options.ScryptBlockSize;
        RequireMemoryLimit(memoryBytes, "scrypt", problems);
    }

    private static void ValidateArgon2id(CipherKdfOptions options, ICollection<string> problems)
    {
        RequireRange(options.Argon2Iterations, MinIterations, MaxArgon2Iterations, "Argon2 iterations", problems);
        RequireParallelism(options.Argon2Parallelism, "Argon2 parallelism", problems);
        int minMemoryKiB = Argon2MinMemoryKiBPerLane * Math.Max(options.Argon2Parallelism, MinParallelism);
        RequireRange(options.Argon2MemoryKiB, minMemoryKiB, MaxArgon2MemoryKiB, "Argon2 memory (KiB)", problems);
    }

    private static void RequireAtLeast(int value, int minimum, string name, ICollection<string> problems)
    {
        if (value < minimum)
        {
            problems.Add($"{name} must be at least {minimum}.");
        }
    }

    private static void RequireRange(int value, int minimum, int maximum, string name, ICollection<string> problems)
    {
        if (value < minimum || value > maximum)
        {
            problems.Add(Format($"{name} must be {minimum:N0} to {maximum:N0}."));
        }
    }

    private static string Format(FormattableString message)
    {
        return message.ToString(CultureInfo.InvariantCulture);
    }

    private static void RequireParallelism(int value, string name, ICollection<string> problems)
    {
        if (value is < MinParallelism or > MaxParallelism)
        {
            problems.Add($"{name} must be {MinParallelism} to {MaxParallelism}.");
        }
    }

    private static void RequireMemoryLimit(long memoryBytes, string name, ICollection<string> problems)
    {
        if (memoryBytes > MaxWorkMemoryBytes)
        {
            problems.Add($"These {name} settings need {memoryBytes / BytesPerMiB} MiB of memory; the limit is {MaxWorkMemoryBytes / BytesPerMiB} MiB.");
        }
    }

    private static byte[] DeriveArgon2id(CipherKdfOptions options, byte[] password, byte[] salt, int keySizeBytes)
    {
        Argon2Parameters parameters = new Argon2Parameters.Builder(Argon2Parameters.Argon2id)
            .WithVersion(Argon2Parameters.Version13)
            .WithIterations(options.Argon2Iterations)
            .WithMemoryAsKB(options.Argon2MemoryKiB)
            .WithParallelism(options.Argon2Parallelism)
            .WithSalt(salt)
            .Build();
        var generator = new Argon2BytesGenerator();
        generator.Init(parameters);
        byte[] key = new byte[keySizeBytes];
        generator.GenerateBytes(password, key);
        return key;
    }
}
