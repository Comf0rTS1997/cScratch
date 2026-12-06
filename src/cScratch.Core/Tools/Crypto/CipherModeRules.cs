using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Paddings;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Which modes a block size allows, their IV and tag sizes, and how to build them.</summary>
internal static class CipherModeRules
{
    private const int BitsPerByte = 8;
    private const int WideBlockBytes = 16;
    private const int NarrowBlockBytes = 8;
    private const int SingleStep = 1;

    private const int GcmMinNonceBytes = 12;
    private const int GcmMaxNonceBytes = 16;
    private const int GcmDefaultNonceBytes = 12;
    private const int GcmMinTagBytes = 12;
    private const int CcmMinNonceBytes = 7;
    private const int CcmMaxNonceBytes = 13;
    private const int CcmDefaultNonceBytes = 12;
    private const int CcmMinTagBytes = 4;
    private const int CcmTagStepBytes = 2;
    private const int EaxMinNonceBytes = 8;
    private const int EaxMaxNonceBytes = 16;
    private const int EaxMinTagBytes = 4;
    private const int OcbMinNonceBytes = 1;
    private const int OcbMaxNonceBytes = 15;
    private const int OcbDefaultNonceBytes = 12;
    private const int OcbMinTagBytes = 8;
    private const int GcmSivNonceBytes = 12;
    private const int FullTagBytes = 16;

    private static readonly CipherMode[] ClassicModes = [CipherMode.Ecb, CipherMode.Cbc, CipherMode.Cfb, CipherMode.Ofb, CipherMode.Ctr, CipherMode.Cts];
    private static readonly CipherMode[] WideBlockModes = [.. ClassicModes, CipherMode.Gcm, CipherMode.Ccm, CipherMode.Eax, CipherMode.Ocb, CipherMode.GcmSiv];
    private static readonly CipherMode[] NarrowBlockModes = [.. ClassicModes, CipherMode.Eax];

    public static IReadOnlyList<CipherMode> ForBlockSize(int blockSizeBytes)
    {
        return blockSizeBytes switch
        {
            WideBlockBytes => WideBlockModes,
            NarrowBlockBytes => NarrowBlockModes,
            _ => ClassicModes,
        };
    }

    public static CipherMode DefaultFor(int blockSizeBytes)
    {
        return blockSizeBytes == WideBlockBytes ? CipherMode.Gcm : CipherMode.Cbc;
    }

    public static bool UsesPadding(CipherMode mode)
    {
        return mode is CipherMode.Ecb or CipherMode.Cbc;
    }

    public static bool IsAead(CipherMode mode)
    {
        return mode is CipherMode.Gcm or CipherMode.Ccm or CipherMode.Eax or CipherMode.Ocb or CipherMode.GcmSiv;
    }

    public static bool IsInsecure(CipherMode mode)
    {
        return mode == CipherMode.Ecb;
    }

    /// <summary>CTS steals ciphertext from the previous block, so it needs at least one whole block.</summary>
    public static int GetMinimumInputBytes(CipherMode mode, int blockSizeBytes)
    {
        return mode == CipherMode.Cts ? blockSizeBytes : 0;
    }

    public static CipherSizeSet? GetIvSizes(CipherMode mode, int blockSizeBytes)
    {
        return mode switch
        {
            CipherMode.Cbc or CipherMode.Cfb or CipherMode.Ofb or CipherMode.Ctr or CipherMode.Cts => CipherSizeSet.Exactly(blockSizeBytes),
            CipherMode.Gcm => CipherSizeSet.Range(GcmMinNonceBytes, GcmMaxNonceBytes, SingleStep, GcmDefaultNonceBytes),
            CipherMode.Ccm => CipherSizeSet.Range(CcmMinNonceBytes, CcmMaxNonceBytes, SingleStep, CcmDefaultNonceBytes),
            CipherMode.Eax => CipherSizeSet.Range(EaxMinNonceBytes, EaxMaxNonceBytes, SingleStep, blockSizeBytes),
            CipherMode.Ocb => CipherSizeSet.Range(OcbMinNonceBytes, OcbMaxNonceBytes, SingleStep, OcbDefaultNonceBytes),
            CipherMode.GcmSiv => CipherSizeSet.Exactly(GcmSivNonceBytes),
            _ => null,
        };
    }

    public static CipherSizeSet? GetTagSizes(CipherMode mode, int blockSizeBytes)
    {
        return mode switch
        {
            CipherMode.Gcm => CipherSizeSet.Range(GcmMinTagBytes, FullTagBytes, SingleStep, FullTagBytes),
            CipherMode.Ccm => CipherSizeSet.Range(CcmMinTagBytes, FullTagBytes, CcmTagStepBytes, FullTagBytes),
            CipherMode.Eax => CipherSizeSet.Range(EaxMinTagBytes, blockSizeBytes, SingleStep, blockSizeBytes),
            CipherMode.Ocb => CipherSizeSet.Range(OcbMinTagBytes, FullTagBytes, SingleStep, FullTagBytes),
            CipherMode.GcmSiv => CipherSizeSet.Exactly(FullTagBytes),
            _ => null,
        };
    }

    public static IBufferedCipher CreateBuffered(CipherMode mode, CipherPadding padding, IBlockCipher engine)
    {
        int blockBits = engine.GetBlockSize() * BitsPerByte;
        return mode switch
        {
            CipherMode.Ecb => WithPadding(new EcbBlockCipher(engine), padding),
            CipherMode.Cbc => WithPadding(new CbcBlockCipher(engine), padding),
            CipherMode.Cfb => new BufferedBlockCipher(new CfbBlockCipher(engine, blockBits)),
            CipherMode.Ofb => new BufferedBlockCipher(new OfbBlockCipher(engine, blockBits)),
            CipherMode.Ctr => new BufferedBlockCipher(new SicBlockCipher(engine)),
            CipherMode.Cts => new CtsBlockCipher(new CbcBlockCipher(engine)),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Not a buffered block cipher mode."),
        };
    }

    public static IAeadCipher CreateAead(CipherMode mode, Func<IBlockCipher> createEngine)
    {
        return mode switch
        {
            CipherMode.Gcm => new GcmBlockCipher(createEngine()),
            CipherMode.Ccm => new CcmBlockCipher(createEngine()),
            CipherMode.Eax => new EaxBlockCipher(createEngine()),
            CipherMode.Ocb => new OcbBlockCipher(createEngine(), createEngine()),
            CipherMode.GcmSiv => new GcmSivBlockCipher(createEngine()),
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Not an AEAD block cipher mode."),
        };
    }

    private static BufferedBlockCipher WithPadding(IBlockCipherMode mode, CipherPadding padding)
    {
        return padding switch
        {
            CipherPadding.None => new BufferedBlockCipher(mode),
            CipherPadding.Pkcs7 => new PaddedBufferedBlockCipher(mode, new Pkcs7Padding()),
            CipherPadding.Iso10126 => new PaddedBufferedBlockCipher(mode, new ISO10126d2Padding()),
            CipherPadding.X923 => new PaddedBufferedBlockCipher(mode, new X923Padding()),
            CipherPadding.Iso7816 => new PaddedBufferedBlockCipher(mode, new ISO7816d4Padding()),
            CipherPadding.ZeroByte => new PaddedBufferedBlockCipher(mode, new ZeroBytePadding()),
            _ => throw new ArgumentOutOfRangeException(nameof(padding), padding, "Unknown padding."),
        };
    }
}
