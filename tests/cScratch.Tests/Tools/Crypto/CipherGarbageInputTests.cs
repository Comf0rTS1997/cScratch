using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Encodings;

namespace cScratch.Tests.Tools.Crypto;

/// <summary>Text that was never encrypted, and any form state, must surface as a CipherException or a problem, never as another exception.</summary>
public sealed class CipherGarbageInputTests
{
    private const int FillerLength = 400;
    private const int IllegalKeyBytes = 3;
    private const int RsaKeyBits = 2048;
    private const int WrongShift = -40;
    private const int ReportedMismatchCount = 10;

    private static readonly string[] GarbageTexts =
    [
        string.Empty,
        " ",
        "\r\n",
        "x",
        "hello",
        "hello world",
        "Hello, world!",
        "not*base64",
        "====",
        "A===",
        "AAAA",
        "AA==",
        "0x",
        "zz",
        "00",
        "-_-_",
        "The quick brown fox jumps over the lazy dog.",
        CipherTestData.SampleText,
        "🦊🦊🦊🦊",
        new string('A', FillerLength),
        new string('f', FillerLength),
        string.Concat(Enumerable.Repeat("Lorem ipsum dolor sit amet, ", FillerLength)),
    ];

    private static readonly string[] MalformedPems =
    [
        "not a pem",
        "-----BEGIN PRIVATE KEY-----\nAAAA\n-----END PRIVATE KEY-----",
        "-----BEGIN PUBLIC KEY-----\n!!!!\n-----END PUBLIC KEY-----",
        "-----BEGIN RSA PRIVATE KEY-----\nAAAAAAAAAAAAAAAAAAAAAAAA\n-----END RSA PRIVATE KEY-----",
        "-----BEGIN ENCRYPTED PRIVATE KEY-----\nAAAA\n-----END ENCRYPTED PRIVATE KEY-----",
        "-----BEGIN CERTIFICATE-----\nAAAA\n-----END CERTIFICATE-----",
        "-----BEGIN PRIVATE KEY-----",
    ];

    private static readonly ToolEncodingFormat[] Formats = Enum.GetValues<ToolEncodingFormat>();

    private static readonly ToolEncoding[] PlaintextEncodings = Enum.GetValues<ToolEncoding>();

    private static readonly CipherDirection[] Directions = Enum.GetValues<CipherDirection>();

    private static readonly CipherOutputLayout[] Layouts = Enum.GetValues<CipherOutputLayout>();

    private readonly CipherService service = new(CipherTestData.Catalog);

    public static TheoryData<string> CipherIds()
    {
        var data = new TheoryData<string>();
        foreach (CipherDescriptor cipher in CipherTestData.Catalog.Ciphers)
        {
            data.Add(cipher.Id);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(CipherIds))]
    public void Decrypt_TextThatWasNeverEncrypted_ThrowsOnlyCipherException(string cipherId)
    {
        CipherDescriptor cipher = CipherTestData.Catalog.Get(cipherId);
        var unexpected = new List<string>();
        foreach (CipherRequest request in BuildRequests(cipher))
        {
            foreach (string text in GarbageTexts)
            {
                CollectUnexpectedFailures(request, text, unexpected);
            }
        }

        Assert.True(unexpected.Count == 0, string.Join(Environment.NewLine, unexpected.Distinct().Take(ReportedMismatchCount)));
    }

    [Theory]
    [MemberData(nameof(CipherIds))]
    public void Validate_AnyFormState_ReturnsProblemsInsteadOfThrowing(string cipherId)
    {
        CipherDescriptor cipher = CipherTestData.Catalog.Get(cipherId);
        foreach (CipherRequest request in BuildRequests(cipher))
        {
            foreach (CipherDirection direction in Directions)
            {
                Assert.NotNull(service.Validate(request, direction));
            }
        }
    }

    private void CollectUnexpectedFailures(CipherRequest request, string text, List<string> unexpected)
    {
        foreach (CipherDirection direction in Directions)
        {
            Exception? failure = Record.Exception(() => Transform(request, text, direction));
            if (failure is not null and not CipherException)
            {
                unexpected.Add($"{direction} {request} text[{text.Length}]: {failure.GetType().Name}: {failure.Message}");
            }
        }
    }

    private string Transform(CipherRequest request, string text, CipherDirection direction)
    {
        return direction == CipherDirection.Encrypt ? service.Encrypt(request, text) : service.Decrypt(request, text);
    }

    private static IEnumerable<CipherRequest> BuildRequests(CipherDescriptor cipher)
    {
        foreach (CipherRequest request in BuildBaseRequests(cipher))
        {
            for (int index = 0; index < PlaintextEncodings.Length; index++)
            {
                // Pairing the two lists covers every value of each without multiplying the run time.
                yield return request with { CiphertextFormat = Formats[index % Formats.Length], PlaintextEncoding = PlaintextEncodings[index] };
            }
        }
    }

    private static IEnumerable<CipherRequest> BuildBaseRequests(CipherDescriptor cipher)
    {
        return cipher.Kind switch
        {
            CipherKind.Asymmetric => RsaRequests(cipher),
            CipherKind.Classical => ClassicalRequests(cipher),
            _ => SymmetricRequests(cipher),
        };
    }

    private static IEnumerable<CipherRequest> RsaRequests(CipherDescriptor cipher)
    {
        CipherRsaKeyPair pair = new CipherKeyGenerator().GenerateRsaKeyPair(RsaKeyBits);
        yield return new CipherRequest { CipherId = cipher.Id, PublicKeyPem = pair.PublicKeyPem, PrivateKeyPem = pair.PrivateKeyPem };
        yield return new CipherRequest { CipherId = cipher.Id };
        yield return new CipherRequest { CipherId = cipher.Id, PublicKeyPem = pair.PublicKeyPem };
        yield return new CipherRequest { CipherId = cipher.Id, PrivateKeyPem = pair.PrivateKeyPem };

        foreach (string pem in MalformedPems)
        {
            yield return new CipherRequest { CipherId = cipher.Id, PublicKeyPem = pem, PrivateKeyPem = pem };
        }
    }

    private static IEnumerable<CipherRequest> ClassicalRequests(CipherDescriptor cipher)
    {
        yield return new CipherRequest { CipherId = cipher.Id, Keyword = "KEY", Key = "0102", KeySource = CipherKeySource.RawKey };
        yield return new CipherRequest { CipherId = cipher.Id, Keyword = string.Empty, Key = string.Empty, Shift = WrongShift };
        yield return new CipherRequest { CipherId = cipher.Id, Keyword = "k3y", Key = "zz", Shift = int.MinValue };
        yield return new CipherRequest { CipherId = cipher.Id, Keyword = "KEY", Key = "00", Shift = int.MaxValue };
    }

    private static IEnumerable<CipherRequest> SymmetricRequests(CipherDescriptor cipher)
    {
        IReadOnlyList<CipherMode> modes = cipher.Modes.Count == 0 ? [CipherMode.None] : cipher.Modes;
        foreach (CipherMode mode in modes)
        {
            IReadOnlyList<CipherPadding> paddings = cipher.UsesPadding(mode) ? cipher.Paddings : [CipherPadding.None];
            foreach (CipherPadding padding in paddings)
            {
                foreach (CipherOutputLayout layout in Layouts)
                {
                    foreach (CipherRequest request in SymmetricKeyVariants(cipher, mode, padding, layout))
                    {
                        yield return request;
                    }
                }
            }
        }
    }

    private static IEnumerable<CipherRequest> SymmetricKeyVariants(CipherDescriptor cipher, CipherMode mode, CipherPadding padding, CipherOutputLayout layout)
    {
        CipherSizeSet keySizes = cipher.KeySizes!;
        var basis = new CipherRequest { CipherId = cipher.Id, Mode = mode, Padding = padding, Layout = layout, KeyDerivation = CipherTestData.FastKdf };
        string key = CipherTestData.RandomHex(keySizes.DefaultBytes);
        string iv = cipher.GetIvSizes(mode) is { } ivSizes ? CipherTestData.RandomHex(ivSizes.DefaultBytes) : string.Empty;
        string salt = CipherTestData.RandomHex(CipherKdfOptions.DefaultSaltSizeBytes);
        yield return basis with { KeySource = CipherKeySource.RawKey, Key = key, Iv = iv };
        yield return basis with { KeySource = CipherKeySource.RawKey, Key = key };
        yield return basis with { KeySource = CipherKeySource.RawKey, Key = key, Iv = iv, AssociatedData = "header", TagSizeBytes = cipher.GetTagSizes(mode)?.MinBytes };
        yield return basis with { KeySource = CipherKeySource.RawKey, Key = CipherTestData.RandomHex(IllegalKeyBytes), Iv = iv };
        yield return basis with { KeySource = CipherKeySource.RawKey, Key = "zz" };
        yield return basis with { Passphrase = CipherTestData.Passphrase, Iv = iv, Salt = salt };
        yield return basis with { Passphrase = CipherTestData.Passphrase };
        yield return basis with { Passphrase = CipherTestData.Passphrase, KeySizeBytes = keySizes.MinBytes };
    }
}
