using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Encodings;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Tools;

/// <summary>The form's input values, their defaults, and the request built from them.</summary>
public sealed partial class CipherPageViewModel
{
    public IReadOnlyList<string> EncodingNames { get; } = ToolOptions.Names(ToolEncodingCatalog.Encodings);

    public IReadOnlyList<string> FormatNames { get; } = ToolOptions.Names(ToolEncodingCatalog.Formats);

    public IReadOnlyList<string> KdfNames { get; } = ToolOptions.Names(CipherCatalog.KdfOptions);

    public IReadOnlyList<string> LayoutNames { get; } = ToolOptions.Names(CipherCatalog.LayoutOptions);

    [ObservableProperty]
    public partial string Passphrase { get; set; }

    [ObservableProperty]
    public partial double DerivedKeySize { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPbkdf2), nameof(ShowScrypt), nameof(ShowArgon2))]
    public partial int SelectedKdfIndex { get; set; }

    [ObservableProperty]
    public partial double Pbkdf2Iterations { get; set; }

    [ObservableProperty]
    public partial double ScryptCost { get; set; }

    [ObservableProperty]
    public partial double ScryptBlockSize { get; set; }

    [ObservableProperty]
    public partial double ScryptParallelism { get; set; }

    [ObservableProperty]
    public partial double Argon2Iterations { get; set; }

    [ObservableProperty]
    public partial double Argon2MemoryKiB { get; set; }

    [ObservableProperty]
    public partial double Argon2Parallelism { get; set; }

    [ObservableProperty]
    public partial double SaltSize { get; set; }

    [ObservableProperty]
    public partial string Salt { get; set; }

    [ObservableProperty]
    public partial int SelectedSaltEncodingIndex { get; set; }

    [ObservableProperty]
    public partial string Key { get; set; }

    [ObservableProperty]
    public partial int SelectedKeyEncodingIndex { get; set; }

    [ObservableProperty]
    public partial string Iv { get; set; }

    [ObservableProperty]
    public partial int SelectedIvEncodingIndex { get; set; }

    [ObservableProperty]
    public partial string AssociatedData { get; set; }

    [ObservableProperty]
    public partial int SelectedAssociatedDataEncodingIndex { get; set; }

    [ObservableProperty]
    public partial double Shift { get; set; }

    [ObservableProperty]
    public partial string Keyword { get; set; }

    [ObservableProperty]
    public partial string PublicKeyPem { get; set; }

    [ObservableProperty]
    public partial string PrivateKeyPem { get; set; }

    [ObservableProperty]
    public partial int SelectedRsaKeySizeIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedPlaintextEncodingIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedCiphertextFormatIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedLayoutIndex { get; set; }

    public bool ShowPbkdf2 => SelectedKdf is CipherKdf.Pbkdf2Sha256 or CipherKdf.Pbkdf2Sha512 or CipherKdf.Pbkdf2Sha1;

    public bool ShowScrypt => SelectedKdf == CipherKdf.Scrypt;

    public bool ShowArgon2 => SelectedKdf == CipherKdf.Argon2id;

    private CipherKdf SelectedKdf => ToolOptions.ValueAt(CipherCatalog.KdfOptions, SelectedKdfIndex);

    private CipherOutputLayout SelectedLayout => ToolOptions.ValueAt(CipherCatalog.LayoutOptions, SelectedLayoutIndex);

    private int SelectedRsaKeySizeBits => keyGenerator.RsaKeySizes[Math.Clamp(SelectedRsaKeySizeIndex, 0, keyGenerator.RsaKeySizes.Count - 1)];

    /// <summary>Rounds a NumberBox value; an empty box (NaN) becomes zero so validation reports it.</summary>
    private static int ToInt(double value)
    {
        return double.IsNaN(value) ? 0 : (int)Math.Clamp(Math.Round(value), int.MinValue, int.MaxValue);
    }

    private static int EncodingIndex(ToolEncoding encoding)
    {
        return ToolOptions.IndexOf(ToolEncodingCatalog.Encodings, encoding);
    }

    private static ToolEncoding EncodingAt(int index)
    {
        return ToolOptions.ValueAt(ToolEncodingCatalog.Encodings, index);
    }

    private void ApplySettings(CipherRequest request)
    {
        CipherKdfOptions kdf = request.KeyDerivation;
        SelectedKeySourceIndex = request.KeySource == CipherKeySource.RawKey ? RawKeySourceIndex : PassphraseSourceIndex;
        SelectedKdfIndex = ToolOptions.IndexOf(CipherCatalog.KdfOptions, kdf.Function);
        Pbkdf2Iterations = kdf.Pbkdf2Iterations;
        ScryptCost = kdf.ScryptCost;
        ScryptBlockSize = kdf.ScryptBlockSize;
        ScryptParallelism = kdf.ScryptParallelism;
        Argon2Iterations = kdf.Argon2Iterations;
        Argon2MemoryKiB = kdf.Argon2MemoryKiB;
        Argon2Parallelism = kdf.Argon2Parallelism;
        SaltSize = kdf.SaltSizeBytes;
        SelectedSaltEncodingIndex = EncodingIndex(request.SaltEncoding);
        SelectedKeyEncodingIndex = EncodingIndex(request.KeyEncoding);
        SelectedIvEncodingIndex = EncodingIndex(request.IvEncoding);
        SelectedAssociatedDataEncodingIndex = EncodingIndex(request.AssociatedDataEncoding);
        SelectedPlaintextEncodingIndex = EncodingIndex(request.PlaintextEncoding);
        SelectedCiphertextFormatIndex = ToolOptions.IndexOf(ToolEncodingCatalog.Formats, request.CiphertextFormat);
        SelectedLayoutIndex = ToolOptions.IndexOf(CipherCatalog.LayoutOptions, request.Layout);
        Shift = request.Shift;
    }

    private CipherRequest BuildRequest()
    {
        CipherDescriptor cipher = SelectedCipher ?? throw new InvalidOperationException("No cipher is selected.");
        return new CipherRequest
        {
            CipherId = cipher.Id,
            Mode = SelectedMode,
            Padding = SelectedPadding,
            KeySource = UsesRawKey ? CipherKeySource.RawKey : CipherKeySource.Passphrase,
            Passphrase = Passphrase,
            KeyDerivation = BuildKdfOptions(),
            KeySizeBytes = ShowDerivedKeySize && !double.IsNaN(DerivedKeySize) ? ToInt(DerivedKeySize) : null,
            Salt = Salt,
            SaltEncoding = EncodingAt(SelectedSaltEncodingIndex),
            Key = Key,
            KeyEncoding = EncodingAt(SelectedKeyEncodingIndex),
            Iv = Iv,
            IvEncoding = EncodingAt(SelectedIvEncodingIndex),
            AssociatedData = AssociatedData,
            AssociatedDataEncoding = EncodingAt(SelectedAssociatedDataEncodingIndex),
            TagSizeBytes = SelectedTagSize,
            Shift = ToInt(Shift),
            Keyword = Keyword,
            PublicKeyPem = PublicKeyPem,
            PrivateKeyPem = PrivateKeyPem,
            PlaintextEncoding = EncodingAt(SelectedPlaintextEncodingIndex),
            CiphertextFormat = ToolOptions.ValueAt(ToolEncodingCatalog.Formats, SelectedCiphertextFormatIndex),
            Layout = SelectedLayout
        };
    }

    private CipherKdfOptions BuildKdfOptions()
    {
        return new CipherKdfOptions
        {
            Function = SelectedKdf,
            Pbkdf2Iterations = ToInt(Pbkdf2Iterations),
            ScryptCost = ToInt(ScryptCost),
            ScryptBlockSize = ToInt(ScryptBlockSize),
            ScryptParallelism = ToInt(ScryptParallelism),
            Argon2Iterations = ToInt(Argon2Iterations),
            Argon2MemoryKiB = ToInt(Argon2MemoryKiB),
            Argon2Parallelism = ToInt(Argon2Parallelism),
            SaltSizeBytes = ToInt(SaltSize)
        };
    }
}
