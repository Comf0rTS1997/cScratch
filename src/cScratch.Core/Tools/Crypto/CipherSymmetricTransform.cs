using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;

namespace cScratch.Core.Tools.Crypto;

/// <summary>Runs a block, stream or AEAD cipher over a whole buffer in a single pass.</summary>
internal static class CipherSymmetricTransform
{
    private const int BitsPerByte = 8;

    public static byte[] Run(CipherDescriptor descriptor, CipherSymmetricInput input, bool forEncryption, byte[] data)
    {
        if (descriptor.IsAead(input.Mode))
        {
            IAeadCipher aead = CreateAead(descriptor, input.Mode);
            aead.Init(forEncryption, CreateAeadParameters(descriptor, input));
            aead.ProcessAadBytes(input.AssociatedData, 0, input.AssociatedData.Length);
            return Finish(aead, data);
        }

        IBufferedCipher cipher = CreateBuffered(descriptor, input);
        cipher.Init(forEncryption, CreateParameters(input));
        return Finish(cipher, data);
    }

    private static IAeadCipher CreateAead(CipherDescriptor descriptor, CipherMode mode)
    {
        if (descriptor.Kind == CipherKind.Aead)
        {
            Func<IAeadCipher> createAead = descriptor.CreateAeadCipher ?? throw MissingFactory(descriptor);
            return createAead();
        }

        return CipherModeRules.CreateAead(mode, descriptor.CreateBlockCipher ?? throw MissingFactory(descriptor));
    }

    private static IBufferedCipher CreateBuffered(CipherDescriptor descriptor, CipherSymmetricInput input)
    {
        if (descriptor.Kind == CipherKind.Stream)
        {
            Func<IStreamCipher> createStream = descriptor.CreateStreamCipher ?? throw MissingFactory(descriptor);
            return new BufferedStreamCipher(createStream());
        }

        Func<IBlockCipher> createBlock = descriptor.CreateBlockCipher ?? throw MissingFactory(descriptor);
        return CipherModeRules.CreateBuffered(input.Mode, input.Padding, createBlock());
    }

    private static ICipherParameters CreateParameters(CipherSymmetricInput input)
    {
        var key = new KeyParameter(input.Key);
        return input.Iv.Length > 0 ? new ParametersWithIV(key, input.Iv) : key;
    }

    private static ICipherParameters CreateAeadParameters(CipherDescriptor descriptor, CipherSymmetricInput input)
    {
        var key = new KeyParameter(input.Key);

        // Fixed-tag engines such as Grain-128AEAD accept only ParametersWithIV.
        if (descriptor.GetTagSizes(input.Mode) is { IsFixed: true })
        {
            return new ParametersWithIV(key, input.Iv);
        }

        return new AeadParameters(key, input.TagSizeBytes * BitsPerByte, input.Iv);
    }

    private static byte[] Finish(IBufferedCipher cipher, byte[] data)
    {
        byte[] output = new byte[cipher.GetOutputSize(data.Length)];
        int length = cipher.ProcessBytes(data, 0, data.Length, output, 0);
        length += cipher.DoFinal(output, length);
        return Trim(output, length);
    }

    private static byte[] Finish(IAeadCipher cipher, byte[] data)
    {
        byte[] output = new byte[cipher.GetOutputSize(data.Length)];
        int length = cipher.ProcessBytes(data, 0, data.Length, output, 0);
        length += cipher.DoFinal(output, length);
        return Trim(output, length);
    }

    private static byte[] Trim(byte[] output, int length)
    {
        return length == output.Length ? output : output[..length];
    }

    private static InvalidOperationException MissingFactory(CipherDescriptor descriptor)
    {
        return new InvalidOperationException($"Cipher '{descriptor.Id}' has no engine factory for its kind.");
    }
}
