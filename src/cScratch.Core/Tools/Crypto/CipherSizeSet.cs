namespace cScratch.Core.Tools.Crypto;

/// <summary>Legal byte lengths for a key, IV or tag as an arithmetic range, plus the length used by default.</summary>
public sealed record CipherSizeSet(int MinBytes, int MaxBytes, int StepBytes, int DefaultBytes)
{
    private const int BitsPerByte = 8;
    private const int SingleStep = 1;
    private const int MaxListedValues = 4;

    public bool IsFixed => MinBytes == MaxBytes;

    public int Count => ((MaxBytes - MinBytes) / StepBytes) + 1;

    public static CipherSizeSet Exactly(int bytes)
    {
        return new CipherSizeSet(bytes, bytes, SingleStep, bytes);
    }

    public static CipherSizeSet Range(int minBytes, int maxBytes, int stepBytes, int defaultBytes)
    {
        return new CipherSizeSet(minBytes, maxBytes, stepBytes, defaultBytes);
    }

    public bool Contains(int bytes)
    {
        return bytes >= MinBytes && bytes <= MaxBytes && (bytes - MinBytes) % StepBytes == 0;
    }

    public IEnumerable<int> EnumerateValues()
    {
        for (int bytes = MinBytes; bytes <= MaxBytes; bytes += StepBytes)
        {
            yield return bytes;
        }
    }

    /// <summary>Describes the sizes for messages, e.g. "16, 24 or 32 bytes (128, 192 or 256 bits)".</summary>
    public string Describe()
    {
        if (Count <= MaxListedValues)
        {
            List<int> bytes = [.. EnumerateValues()];
            string byteList = JoinWithOr(bytes);
            string bitList = JoinWithOr([.. bytes.Select(value => value * BitsPerByte)]);
            return $"{byteList} bytes ({bitList} bits)";
        }

        string steps = StepBytes == SingleStep ? string.Empty : $" in steps of {StepBytes}";
        return $"{MinBytes} to {MaxBytes} bytes{steps}";
    }

    private static string JoinWithOr(IReadOnlyList<int> values)
    {
        if (values.Count == 1)
        {
            return $"{values[0]}";
        }

        return $"{string.Join(", ", values.Take(values.Count - 1))} or {values[^1]}";
    }
}
