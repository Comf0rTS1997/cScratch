namespace cScratch.Core.Tools.Crypto;

/// <summary>Any encrypt or decrypt failure, already phrased for the user; the library error stays as the inner exception.</summary>
public sealed class CipherException : Exception
{
    public CipherException(string message)
        : base(message)
    {
    }

    public CipherException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
