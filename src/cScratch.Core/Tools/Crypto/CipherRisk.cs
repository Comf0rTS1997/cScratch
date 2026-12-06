namespace cScratch.Core.Tools.Crypto;

/// <summary>Whether the UI should warn about a cipher, and the reason it shows.</summary>
internal readonly record struct CipherRisk(bool IsInsecure, string Note)
{
    public static CipherRisk None => new(false, string.Empty);

    public static CipherRisk Insecure(string note)
    {
        return new CipherRisk(true, note);
    }

    public static CipherRisk Caution(string note)
    {
        return new CipherRisk(false, note);
    }
}
