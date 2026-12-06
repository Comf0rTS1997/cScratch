using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Modes;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Catalog entry describing a cipher's sizes, modes, paddings and dialog fields.</summary>
public sealed class CipherDescriptor
{
    internal CipherDescriptor(string id, string displayName, CipherKind kind, CipherRisk risk, CipherEngine engine)
    {
        Id = id;
        DisplayName = displayName;
        Kind = kind;
        IsInsecure = risk.IsInsecure;
        SecurityNote = risk.Note;
        Engine = engine;
    }

    public string Id { get; }

    public string DisplayName { get; }

    public CipherKind Kind { get; }

    /// <summary>True when the UI should warn that the cipher is broken or obsolete.</summary>
    public bool IsInsecure { get; }

    /// <summary>Short reason to show beside the cipher; empty when there is nothing to say.</summary>
    public string SecurityNote { get; }

    /// <summary>Block size of block ciphers; zero for everything else.</summary>
    public int BlockSizeBytes { get; internal init; }

    /// <summary>Legal symmetric key lengths; null when the cipher takes no symmetric key.</summary>
    public CipherSizeSet? KeySizes { get; internal init; }

    public IReadOnlyList<CipherMode> Modes { get; internal init; } = [];

    public CipherMode DefaultMode { get; internal init; } = CipherMode.None;

    /// <summary>Paddings offered for the modes that pad (ECB and CBC).</summary>
    public IReadOnlyList<CipherPadding> Paddings { get; internal init; } = [];

    public CipherPadding DefaultPadding => Paddings.Count > 0 ? CipherPadding.Pkcs7 : CipherPadding.None;

    internal CipherFields BaseFields { get; init; }

    internal CipherSizeSet? NonceSizes { get; init; }

    internal CipherSizeSet? TagSizes { get; init; }

    internal CipherEngine Engine { get; }

    internal Func<IBlockCipher>? CreateBlockCipher { get; init; }

    internal Func<IStreamCipher>? CreateStreamCipher { get; init; }

    internal Func<IAeadCipher>? CreateAeadCipher { get; init; }

    public bool IsAead(CipherMode mode)
    {
        return Kind == CipherKind.Aead || (Kind == CipherKind.Block && CipherModeRules.IsAead(mode));
    }

    public bool UsesPadding(CipherMode mode)
    {
        return Kind == CipherKind.Block && CipherModeRules.UsesPadding(mode);
    }

    /// <summary>True when the cipher itself or the chosen mode (ECB) deserves a warning.</summary>
    public bool IsInsecureWith(CipherMode mode)
    {
        return IsInsecure || (Kind == CipherKind.Block && CipherModeRules.IsInsecure(mode));
    }

    /// <summary>Legal IV or nonce lengths for the mode; null when no IV is used.</summary>
    public CipherSizeSet? GetIvSizes(CipherMode mode)
    {
        return Kind == CipherKind.Block ? CipherModeRules.GetIvSizes(mode, BlockSizeBytes) : NonceSizes;
    }

    /// <summary>Legal AEAD tag lengths for the mode; null when the mode is not authenticated.</summary>
    public CipherSizeSet? GetTagSizes(CipherMode mode)
    {
        return Kind switch
        {
            CipherKind.Block => CipherModeRules.GetTagSizes(mode, BlockSizeBytes),
            CipherKind.Aead => TagSizes,
            _ => null,
        };
    }

    /// <summary>Fields the dialog should show for this cipher in the given mode.</summary>
    public CipherFields GetFields(CipherMode mode)
    {
        CipherFields fields = BaseFields;
        if (Modes.Count > 0)
        {
            fields |= CipherFields.Mode;
        }

        if (UsesPadding(mode))
        {
            fields |= CipherFields.Padding;
        }

        if (GetIvSizes(mode) is not null)
        {
            fields |= CipherFields.Iv;
        }

        if (IsAead(mode))
        {
            fields |= CipherFields.AssociatedData;
        }

        if (GetTagSizes(mode) is { IsFixed: false })
        {
            fields |= CipherFields.TagSize;
        }

        return fields;
    }

    /// <summary>The mode that actually applies: the requested one for block ciphers, None otherwise.</summary>
    internal CipherMode ResolveMode(CipherMode requested)
    {
        return Kind == CipherKind.Block ? requested : CipherMode.None;
    }
}
