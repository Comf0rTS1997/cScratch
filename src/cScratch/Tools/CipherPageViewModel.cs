using System.ComponentModel;
using cScratch.Core.Tools.Crypto;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Tools;

/// <summary>Encrypt or decrypt page, fixed when it is created: a cipher form built from the catalog, live validation, and the result.</summary>
public sealed partial class CipherPageViewModel : ToolPageViewModel
{
    private const string DefaultCipherId = "aes";
    private const string ProblemBullet = "• ";
    private const int NoSelection = -1;
    private const string EncryptTitle = "Encrypt text";
    private const string DecryptTitle = "Decrypt text";
    private const string EncryptRunText = "Encrypt";
    private const string DecryptRunText = "Decrypt";

    // A wrapping TextBox lays out all of its text, so very long results are previewed rather than shown whole.
    private const int MaxPreviewCharacters = 20_000;

    private readonly ICipherService cipherService;
    private readonly ICipherKeyGenerator keyGenerator;
    private readonly IToolClipboard clipboard;
    private readonly ToolLatestRun cipherRun = new();
    private readonly IReadOnlyList<CipherKind> kinds;
    private readonly IReadOnlyList<CipherDescriptor> allCiphers;
    private ToolTargetSnapshot? outputSource;
    private bool isCipherLoaded;
    private int updateDepth;

    public CipherPageViewModel(
        CipherDirection direction,
        ToolTargetTracker target,
        CipherCatalog catalog,
        ICipherService cipherService,
        ICipherKeyGenerator keyGenerator,
        IToolClipboard clipboard)
        : base(target)
    {
        Direction = direction;
        this.cipherService = cipherService;
        this.keyGenerator = keyGenerator;
        this.clipboard = clipboard;
        allCiphers = catalog.Ciphers;
        kinds = [.. allCiphers.Select(cipher => cipher.Kind).Distinct()];
        KindNames = [.. kinds.Select(DescribeKind)];
        RsaKeySizeNames = [.. keyGenerator.RsaKeySizes.Select(bits => $"{bits} bits")];

        // Initial values are not user edits, so they must not trigger validation before a cipher is loaded.
        updateDepth++;
        Passphrase = string.Empty;
        Salt = string.Empty;
        Key = string.Empty;
        Iv = string.Empty;
        AssociatedData = string.Empty;
        Keyword = string.Empty;
        PublicKeyPem = string.Empty;
        PrivateKeyPem = string.Empty;
        Output = string.Empty;
        Problems = string.Empty;
        CipherNames = [];
        ModeNames = [];
        PaddingNames = [];
        TagSizeNames = [];
        ApplySettings(new CipherRequest { CipherId = DefaultCipherId });
        updateDepth--;
    }

    public IReadOnlyList<string> KindNames { get; }

    public IReadOnlyList<string> RsaKeySizeNames { get; }

    public CipherDirection Direction { get; }

    [ObservableProperty]
    public partial int SelectedKindIndex { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> CipherNames { get; private set; }

    [ObservableProperty]
    public partial int SelectedCipherIndex { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOutput), nameof(OutputPreview), nameof(OutputNote), nameof(HasOutputNote), nameof(OutputSourceText))]
    [NotifyCanExecuteChangedFor(nameof(CopyOutputCommand), nameof(ReplaceInEditorCommand))]
    public partial string Output { get; private set; }

    [ObservableProperty]
    public partial string Problems { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRun))]
    public partial bool HasProblems { get; private set; }

    public bool HasOutput => Output.Length > 0;

    /// <summary>The result as shown; Copy and Replace in editor always use the whole Output.</summary>
    public string OutputPreview => HasOutputNote ? Output[..PreviewLength()] : Output;

    public bool HasOutputNote => Output.Length > MaxPreviewCharacters;

    public string OutputNote => HasOutputNote
        ? $"Showing the first {PreviewLength():N0} of {Output.Length:N0} characters. Copy and Replace in editor use the whole result."
        : string.Empty;

    /// <summary>Says which text the result belongs to, because Replace in editor puts it back exactly there.</summary>
    public string OutputSourceText => HasOutput && outputSource is { } source
        ? $"Made from {(source.Target.IsSelection ? "the selection" : "the whole text")}, {source.Target.Text.Length:N0} characters. Replace in editor puts the result back there."
        : string.Empty;

    public bool CanRun => !HasProblems && !IsBusy && SelectedCipher is not null;

    public string Title => Direction == CipherDirection.Encrypt ? EncryptTitle : DecryptTitle;

    public string RunText => Direction == CipherDirection.Encrypt ? EncryptRunText : DecryptRunText;

    private CipherDescriptor? SelectedCipher => ItemAt(ciphers, SelectedCipherIndex);

    protected override void OnActivated()
    {
        EnsureCipherLoaded();
        RefreshForm();
    }

    /// <summary>Drops every secret and the result, keeping the non-secret choices for the next time the page is shown.</summary>
    protected override void OnDeactivated()
    {
        cipherRun.Cancel();
        RunUpdate(ClearSecrets);
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName == nameof(IsBusy))
        {
            OnPropertyChanged(nameof(CanRun));
            return;
        }

        if (updateDepth > 0 || e.PropertyName is null || !FormInputNames.Contains(e.PropertyName))
        {
            return;
        }

        // A result made with other settings must not be copied or put in the editor by mistake.
        cipherRun.Cancel();
        ClearOutput();
        RefreshForm();
    }

    private static T? ItemAt<T>(IReadOnlyList<T> items, int index)
        where T : class
    {
        return index >= 0 && index < items.Count ? items[index] : null;
    }

    private static string DescribeKind(CipherKind kind)
    {
        return kind switch
        {
            CipherKind.Block => "Block ciphers",
            CipherKind.Stream => "Stream ciphers",
            CipherKind.Aead => "Authenticated ciphers (AEAD)",
            CipherKind.Asymmetric => "Public key (RSA)",
            CipherKind.Classical => "Classical ciphers",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown cipher kind.")
        };
    }

    partial void OnSelectedKindIndexChanged(int value)
    {
        if (updateDepth > 0 || value < 0 || value >= kinds.Count)
        {
            return;
        }

        RunUpdate(() => LoadKind(kinds[value], null));
    }

    partial void OnSelectedCipherIndexChanged(int value)
    {
        if (updateDepth > 0 || SelectedCipher is not { } cipher)
        {
            return;
        }

        RunUpdate(() => LoadCipher(cipher));
    }

    partial void OnSelectedModeIndexChanged(int value)
    {
        if (updateDepth > 0 || value < 0 || value >= modes.Count || SelectedCipher is not { } cipher)
        {
            return;
        }

        preferredMode = modes[value];
        RunUpdate(() => LoadModeOptions(cipher));
    }

    [RelayCommand]
    private Task RunAsync()
    {
        if (!CanRun)
        {
            return Task.CompletedTask;
        }

        ClearOutput();
        return RunReportedAsync(
            async cancellationToken =>
            {
                // Building the request inside the reported work keeps any failure in the error bar instead of the command.
                CipherRequest request = BuildRequest();

                // The target is read now, at the moment of the click, and not when the page was opened.
                ToolTargetSnapshot source = Target.Capture();
                string result = await Task.Run(() => Transform(request, source.Target.Text), cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                outputSource = source;
                Output = result;
            },
            cipherRun.Restart());
    }

    [RelayCommand(CanExecute = nameof(HasOutput))]
    private void CopyOutput()
    {
        RunReported(() => clipboard.SetText(Output));
    }

    [RelayCommand(CanExecute = nameof(HasOutput))]
    private void ReplaceInEditor()
    {
        RunReported(() =>
        {
            ToolTargetSnapshot source = outputSource ?? throw new InvalidOperationException("The result has no source text.");
            Target.Replace(source, Output);
            ClearOutput();
        });
    }

    /// <summary>Keeps a surrogate pair whole at the cut.</summary>
    private int PreviewLength()
    {
        return char.IsHighSurrogate(Output[MaxPreviewCharacters - 1]) ? MaxPreviewCharacters - 1 : MaxPreviewCharacters;
    }

    private string Transform(CipherRequest request, string text)
    {
        return Direction == CipherDirection.Encrypt ? cipherService.Encrypt(request, text) : cipherService.Decrypt(request, text);
    }

    private void EnsureCipherLoaded()
    {
        if (isCipherLoaded)
        {
            return;
        }

        isCipherLoaded = true;
        RunUpdate(LoadDefaultCipher);
    }

    private void ClearOutput()
    {
        outputSource = null;
        Output = string.Empty;
    }

    private void RunUpdate(Action update)
    {
        updateDepth++;
        try
        {
            update();
        }
        finally
        {
            updateDepth--;
        }
    }

    private void LoadDefaultCipher()
    {
        CipherDescriptor cipher = allCiphers.FirstOrDefault(candidate => string.Equals(candidate.Id, DefaultCipherId, StringComparison.OrdinalIgnoreCase))
            ?? allCiphers[0];
        SelectedKindIndex = kinds.ToList().IndexOf(cipher.Kind);
        LoadKind(cipher.Kind, cipher.Id);
    }

    private void LoadKind(CipherKind kind, string? preferredCipherId)
    {
        // Clearing the index first guarantees a change notification, so the combo box reselects after its items change.
        SelectedCipherIndex = NoSelection;
        ciphers = [.. allCiphers.Where(cipher => cipher.Kind == kind)];
        CipherNames = [.. ciphers.Select(cipher => cipher.DisplayName)];
        int index = preferredCipherId is null ? NoSelection : IndexOfCipher(preferredCipherId);
        SelectedCipherIndex = Math.Max(index, 0);
        LoadCipher(ciphers[SelectedCipherIndex]);
    }

    private int IndexOfCipher(string cipherId)
    {
        for (int index = 0; index < ciphers.Count; index++)
        {
            if (string.Equals(ciphers[index].Id, cipherId, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return NoSelection;
    }

    private void RefreshForm()
    {
        RunUpdate(() =>
        {
            foreach (string name in FormStateNames)
            {
                OnPropertyChanged(name);
            }

            // A form state that validation cannot handle must surface in the error bar, not end the app.
            RunReported(Revalidate);
        });
    }

    private void Revalidate()
    {
        IReadOnlyList<string> problems = SelectedCipher is null
            ? ["Choose a cipher."]
            : cipherService.Validate(BuildRequest(), Direction);
        Problems = string.Join(Environment.NewLine, problems.Select(problem => ProblemBullet + problem));
        HasProblems = problems.Count > 0;
    }

    private void ClearSecrets()
    {
        Passphrase = string.Empty;
        Key = string.Empty;
        Salt = string.Empty;
        Iv = string.Empty;
        AssociatedData = string.Empty;
        Keyword = string.Empty;
        PublicKeyPem = string.Empty;
        PrivateKeyPem = string.Empty;
        ClearOutput();
    }
}
