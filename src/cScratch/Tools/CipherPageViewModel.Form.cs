using System.Collections.Frozen;
using cScratch.Core.Tools.Crypto;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Tools;

/// <summary>Option lists and the field visibility derived from the chosen cipher and mode.</summary>
public sealed partial class CipherPageViewModel
{
    private const int BitsPerByte = 8;
    private const int PassphraseSourceIndex = 0;
    private const int RawKeySourceIndex = 1;
    private const string IvLabel = "IV";
    private const string NonceLabel = "Nonce";
    private const string EcbNote = "ECB mode encrypts equal blocks to equal ciphertext, so patterns in the data stay visible.";

    private static readonly FrozenSet<string> FormInputNames = FrozenSet.Create(
        StringComparer.Ordinal,
        nameof(SelectedKindIndex),
        nameof(SelectedCipherIndex),
        nameof(SelectedModeIndex),
        nameof(SelectedPaddingIndex),
        nameof(SelectedKeySourceIndex),
        nameof(Passphrase),
        nameof(DerivedKeySize),
        nameof(SelectedKdfIndex),
        nameof(Pbkdf2Iterations),
        nameof(ScryptCost),
        nameof(ScryptBlockSize),
        nameof(ScryptParallelism),
        nameof(Argon2Iterations),
        nameof(Argon2MemoryKiB),
        nameof(Argon2Parallelism),
        nameof(SaltSize),
        nameof(Salt),
        nameof(SelectedSaltEncodingIndex),
        nameof(Key),
        nameof(SelectedKeyEncodingIndex),
        nameof(Iv),
        nameof(SelectedIvEncodingIndex),
        nameof(AssociatedData),
        nameof(SelectedAssociatedDataEncodingIndex),
        nameof(SelectedTagSizeIndex),
        nameof(Shift),
        nameof(Keyword),
        nameof(PublicKeyPem),
        nameof(PrivateKeyPem),
        nameof(SelectedPlaintextEncodingIndex),
        nameof(SelectedCiphertextFormatIndex),
        nameof(SelectedLayoutIndex));

    private static readonly string[] FormStateNames =
    [
        nameof(ShowMode),
        nameof(ShowPadding),
        nameof(ShowKeySourceChoice),
        nameof(UsesPassphrase),
        nameof(UsesRawKey),
        nameof(ShowDerivedKeySize),
        nameof(KeySizeHint),
        nameof(ShowIv),
        nameof(IvHeader),
        nameof(IvHint),
        nameof(SaltHint),
        nameof(ShowAssociatedData),
        nameof(ShowTagSize),
        nameof(ShowShift),
        nameof(ShowKeyword),
        nameof(ShowRsaKeys),
        nameof(ShowByteEncodings),
        nameof(ShowLayout),
        nameof(ShowOptions),
        nameof(LayoutDescription),
        nameof(ShowPbkdf2),
        nameof(ShowScrypt),
        nameof(ShowArgon2),
        nameof(IsInsecure),
        nameof(HasSecurityNote),
        nameof(SecurityTitle),
        nameof(SecurityNote),
        nameof(CanRun)
    ];

    private IReadOnlyList<CipherDescriptor> ciphers = [];
    private IReadOnlyList<CipherMode> modes = [];
    private IReadOnlyList<CipherPadding> paddings = [];
    private IReadOnlyList<int> tagSizes = [];
    private CipherMode? preferredMode;
    private CipherPadding? preferredPadding;
    private int? preferredTagSize;

    public IReadOnlyList<string> KeySourceNames { get; } = ["Passphrase", "Raw key"];

    [ObservableProperty]
    public partial IReadOnlyList<string> ModeNames { get; private set; }

    [ObservableProperty]
    public partial int SelectedModeIndex { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> PaddingNames { get; private set; }

    [ObservableProperty]
    public partial int SelectedPaddingIndex { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> TagSizeNames { get; private set; }

    [ObservableProperty]
    public partial int SelectedTagSizeIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedKeySourceIndex { get; set; }

    public bool ShowMode => Fields.HasFlag(CipherFields.Mode);

    public bool ShowPadding => Fields.HasFlag(CipherFields.Padding);

    public bool ShowKeySourceChoice => Fields.HasFlag(CipherFields.Passphrase) && Fields.HasFlag(CipherFields.RawKey);

    public bool UsesPassphrase => Fields.HasFlag(CipherFields.Passphrase) && SelectedKeySourceIndex != RawKeySourceIndex;

    public bool UsesRawKey => Fields.HasFlag(CipherFields.RawKey) && !UsesPassphrase;

    public bool ShowDerivedKeySize => UsesPassphrase && SelectedCipher?.KeySizes is { IsFixed: false };

    /// <summary>True when the chosen cipher has at least one setting that belongs in the collapsed Options group.</summary>
    public bool ShowOptions => ShowMode || ShowPadding || ShowTagSize || ShowDerivedKeySize || ShowByteEncodings || ShowLayout;

    public string KeySizeHint => SelectedCipher?.KeySizes is { } sizes ? $"Key size: {sizes.Describe()}." : "Any length of at least one byte.";

    public bool ShowIv => Fields.HasFlag(CipherFields.Iv);

    public string IvHeader => SelectedCipher is { } cipher && (cipher.IsAead(SelectedMode) || cipher.Kind == CipherKind.Stream) ? NonceLabel : IvLabel;

    public string IvHint => SelectedCipher?.GetIvSizes(SelectedMode) is { } sizes ? $"{IvHeader} size: {sizes.Describe()}. {DescribeOptionalValue()}" : string.Empty;

    public string SaltHint => DescribeOptionalValue();

    public bool ShowAssociatedData => Fields.HasFlag(CipherFields.AssociatedData);

    public bool ShowTagSize => Fields.HasFlag(CipherFields.TagSize);

    public bool ShowShift => Fields.HasFlag(CipherFields.Shift);

    public bool ShowKeyword => Fields.HasFlag(CipherFields.Keyword);

    public bool ShowRsaKeys => Fields.HasFlag(CipherFields.RsaPublicKey) || Fields.HasFlag(CipherFields.RsaPrivateKey);

    /// <summary>Classical ciphers map text to text, except XOR, which works on bytes like the modern ciphers.</summary>
    public bool ShowByteEncodings => SelectedCipher is { } cipher && (cipher.Kind != CipherKind.Classical || Fields.HasFlag(CipherFields.RawKey));

    public bool ShowLayout => SelectedCipher?.Kind is CipherKind.Block or CipherKind.Stream or CipherKind.Aead;

    public string LayoutDescription => SelectedLayout == CipherOutputLayout.Envelope
        ? "Generated salt and IV are stored in front of the ciphertext, so decrypting needs only the passphrase or key."
        : "Only the ciphertext and tag; enter the same salt and IV yourself when decrypting.";

    public bool IsInsecure => SelectedCipher?.IsInsecureWith(SelectedMode) ?? false;

    public string SecurityNote => DescribeSecurity();

    public bool HasSecurityNote => SecurityNote.Length > 0;

    public string SecurityTitle => IsInsecure ? "Not secure" : "Note";

    private CipherFields Fields => SelectedCipher?.GetFields(SelectedMode) ?? CipherFields.None;

    private CipherMode SelectedMode => SelectedModeIndex >= 0 && SelectedModeIndex < modes.Count
        ? modes[SelectedModeIndex]
        : SelectedCipher?.DefaultMode ?? CipherMode.None;

    private CipherPadding SelectedPadding => SelectedPaddingIndex >= 0 && SelectedPaddingIndex < paddings.Count
        ? paddings[SelectedPaddingIndex]
        : SelectedCipher?.DefaultPadding ?? CipherPadding.None;

    private int? SelectedTagSize => ShowTagSize && SelectedTagSizeIndex >= 0 && SelectedTagSizeIndex < tagSizes.Count
        ? tagSizes[SelectedTagSizeIndex]
        : null;

    private static int IndexOrDefault<T>(IReadOnlyList<T> items, T? preferred, T fallback)
        where T : struct
    {
        int index = preferred is { } value ? IndexOf(items, value) : NoSelection;
        return index >= 0 ? index : Math.Max(IndexOf(items, fallback), 0);
    }

    private static int IndexOf<T>(IReadOnlyList<T> items, T value)
        where T : struct
    {
        for (int index = 0; index < items.Count; index++)
        {
            if (EqualityComparer<T>.Default.Equals(items[index], value))
            {
                return index;
            }
        }

        return NoSelection;
    }

    private static string DescribeSize(int bytes)
    {
        return $"{bytes} bytes ({bytes * BitsPerByte} bits)";
    }

    partial void OnSelectedPaddingIndexChanged(int value)
    {
        if (updateDepth > 0 || value < 0 || value >= paddings.Count)
        {
            return;
        }

        preferredPadding = paddings[value];
    }

    partial void OnSelectedTagSizeIndexChanged(int value)
    {
        if (updateDepth > 0 || value < 0 || value >= tagSizes.Count)
        {
            return;
        }

        preferredTagSize = tagSizes[value];
    }

    private void LoadCipher(CipherDescriptor cipher)
    {
        SelectedModeIndex = NoSelection;
        modes = cipher.Modes;
        ModeNames = [.. modes.Select(CipherCatalog.GetModeName)];
        SelectedModeIndex = modes.Count == 0 ? NoSelection : IndexOrDefault(modes, preferredMode, cipher.DefaultMode);
        DerivedKeySize = cipher.KeySizes?.DefaultBytes ?? 0;
        LoadModeOptions(cipher);
    }

    private void LoadModeOptions(CipherDescriptor cipher)
    {
        CipherMode mode = SelectedMode;
        SelectedPaddingIndex = NoSelection;
        paddings = cipher.UsesPadding(mode) ? cipher.Paddings : [];
        PaddingNames = [.. paddings.Select(CipherCatalog.GetPaddingName)];
        SelectedPaddingIndex = paddings.Count == 0 ? NoSelection : IndexOrDefault(paddings, preferredPadding, cipher.DefaultPadding);

        SelectedTagSizeIndex = NoSelection;
        CipherSizeSet? sizes = cipher.GetTagSizes(mode);
        tagSizes = sizes is null ? [] : [.. sizes.EnumerateValues()];
        TagSizeNames = [.. tagSizes.Select(DescribeSize)];
        SelectedTagSizeIndex = sizes is null ? NoSelection : IndexOrDefault(tagSizes, preferredTagSize, sizes.DefaultBytes);
    }

    private string DescribeOptionalValue()
    {
        if (SelectedLayout == CipherOutputLayout.Raw)
        {
            return "Required, because raw output doesn't store it.";
        }

        return Direction == CipherDirection.Encrypt
            ? "Leave empty to generate a random one and store it in the output."
            : "Leave empty to read it from the start of the ciphertext.";
    }

    private string DescribeSecurity()
    {
        if (SelectedCipher is not { } cipher)
        {
            return string.Empty;
        }

        bool ecb = cipher.Kind == CipherKind.Block && SelectedMode == CipherMode.Ecb;
        if (!ecb)
        {
            return cipher.SecurityNote;
        }

        return cipher.SecurityNote.Length == 0 ? EcbNote : $"{cipher.SecurityNote} {EcbNote}";
    }
}
