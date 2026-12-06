using cScratch.Core.Tools.Crypto;

namespace cScratch.Tests.Tools.Crypto;

public sealed class CipherKeyDerivationTests
{
    private const int MinArgon2MemoryKiB = 8;
    private const int PowerOfTwoStep = 2;

    [Fact]
    public void Validate_Defaults_HaveNoProblems()
    {
        foreach (CipherKdf kdf in Enum.GetValues<CipherKdf>())
        {
            List<string> problems = [];

            CipherKeyDerivation.Validate(new CipherKdfOptions { Function = kdf }, problems);

            Assert.Empty(problems);
        }
    }

    [Fact]
    public void Validate_LimitsThemselves_HaveNoProblems()
    {
        List<string> problems = [];

        CipherKeyDerivation.Validate(new CipherKdfOptions { Pbkdf2Iterations = CipherKeyDerivation.MaxPbkdf2Iterations }, problems);
        CipherKeyDerivation.Validate(new CipherKdfOptions { Function = CipherKdf.Scrypt, ScryptCost = CipherKeyDerivation.MaxScryptCost }, problems);
        CipherKeyDerivation.Validate(
            new CipherKdfOptions
            {
                Function = CipherKdf.Argon2id,
                Argon2Iterations = CipherKeyDerivation.MaxArgon2Iterations,
                Argon2MemoryKiB = CipherKeyDerivation.MaxArgon2MemoryKiB
            },
            problems);

        Assert.Empty(problems);
    }

    [Theory]
    [InlineData(CipherKdf.Pbkdf2Sha256)]
    [InlineData(CipherKdf.Pbkdf2Sha512)]
    [InlineData(CipherKdf.Pbkdf2Sha1)]
    public void Validate_TooManyPbkdf2Iterations_ReportsTheLimit(CipherKdf kdf)
    {
        List<string> problems = [];
        var options = new CipherKdfOptions { Function = kdf, Pbkdf2Iterations = CipherKeyDerivation.MaxPbkdf2Iterations + 1 };

        CipherKeyDerivation.Validate(options, problems);

        Assert.Equal("PBKDF2 iterations must be 1 to 10,000,000.", Assert.Single(problems));
    }

    [Fact]
    public void Validate_ScryptCostAboveLimit_ReportsTheLimit()
    {
        List<string> problems = [];
        var options = new CipherKdfOptions { Function = CipherKdf.Scrypt, ScryptCost = CipherKeyDerivation.MaxScryptCost * PowerOfTwoStep, ScryptBlockSize = 1 };

        CipherKeyDerivation.Validate(options, problems);

        Assert.Contains("scrypt cost (N) must be a power of two from 2 to 1,048,576.", problems);
    }

    [Fact]
    public void Validate_TooManyArgon2Iterations_ReportsTheLimit()
    {
        List<string> problems = [];
        var options = new CipherKdfOptions { Function = CipherKdf.Argon2id, Argon2Iterations = CipherKeyDerivation.MaxArgon2Iterations + 1 };

        CipherKeyDerivation.Validate(options, problems);

        Assert.Equal("Argon2 iterations must be 1 to 64.", Assert.Single(problems));
    }

    [Fact]
    public void Validate_Argon2MemoryAboveLimit_ReportsTheLimit()
    {
        List<string> problems = [];
        var options = new CipherKdfOptions { Function = CipherKdf.Argon2id, Argon2MemoryKiB = CipherKeyDerivation.MaxArgon2MemoryKiB + 1 };

        CipherKeyDerivation.Validate(options, problems);

        Assert.Equal($"Argon2 memory (KiB) must be {MinArgon2MemoryKiB} to 1,048,576.", Assert.Single(problems));
    }
}
