namespace cScratch.Core.Tools.Barcodes;

/// <summary>Computes the GS1 check digit shared by EAN and UPC codes.</summary>
internal static class BarcodeCheckDigit
{
    private const int OddWeight = 3;
    private const int EvenWeight = 1;
    private const int DecimalBase = 10;
    private const int UpcEBodyLength = 6;
    private const char Zero = '0';

    /// <summary>The check digit for a digits-only body; the rightmost digit is weighted three.</summary>
    internal static char ForBody(string body)
    {
        int sum = 0;
        for (int index = 0; index < body.Length; index++)
        {
            int digit = body[body.Length - 1 - index] - Zero;
            sum += digit * (index % 2 == 0 ? OddWeight : EvenWeight);
        }

        return (char)(Zero + ((DecimalBase - (sum % DecimalBase)) % DecimalBase));
    }

    /// <summary>The check digit for a UPC-E number: the number system digit plus six digits.</summary>
    internal static char ForUpcE(string numberAndBody)
    {
        return ForBody(ExpandUpcE(numberAndBody));
    }

    private static string ExpandUpcE(string numberAndBody)
    {
        char numberSystem = numberAndBody[0];
        string body = numberAndBody.Substring(1, UpcEBodyLength);
        char last = body[^1];
        string expanded = last switch
        {
            '0' or '1' or '2' => string.Concat(body.AsSpan(0, 2), last.ToString(), "0000", body.AsSpan(2, 3)),
            '3' => string.Concat(body.AsSpan(0, 3), "00000", body.AsSpan(3, 2)),
            '4' => string.Concat(body.AsSpan(0, 4), "00000", body.AsSpan(4, 1)),
            _ => string.Concat(body.AsSpan(0, 5), "0000", last.ToString()),
        };

        return numberSystem + expanded;
    }
}
