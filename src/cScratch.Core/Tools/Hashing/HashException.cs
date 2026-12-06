namespace cScratch.Core.Tools.Hashing;

/// <summary>A hashing request the user can fix, such as an unknown algorithm or an invalid output length.</summary>
public sealed class HashException : Exception
{
    public HashException(string message)
        : base(message)
    {
    }

    public HashException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
