using System.Globalization;
using System.Text;
using cScratch.Core.Scripting;

namespace cScratch.Tests.Scripting;

/// <summary>Deterministic large CSV and JSON documents for the scripting benchmark.</summary>
internal static class ScriptBenchmarkData
{
    public const int Megabyte = 1 << 20;

    private const int Seed = 20261116;
    private const char LineBreak = '\n';
    private const string CsvHeader = "id,name,company,email,amount,date,city,notes";
    private const string DateFormat = "yyyy-MM-dd";
    private const string AmountFormat = "F2";
    private const int MaxAmountCents = 1_000_000;
    private const int CentsPerUnit = 100;
    private const int DaySpan = 3650;

    private static readonly DateTime firstDate = new(2015, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly string[] firstNames = ["Ada", "Alan", "Grace", "Linus", "Ken", "Dennis", "Edsger", "Barbara"];
    private static readonly string[] lastInitials = ["L.", "T.", "H.", "R.", "D.", "K."];
    private static readonly string[] companies = ["Acme", "Globex", "Initech", "Hooli", "Stark", "Wayne"];
    private static readonly string[] suffixes = ["Inc", "Ltd", "LLC", "AG"];
    private static readonly string[] cities = ["Berlin", "London", "Paris", "Tokyo", "Oslo", "Lima"];
    private static readonly string[] words = ["red", "blue", "green", "fox", "owl", "cat", "sun", "sky"];

    /// <summary>A header plus 8-column rows, two of them quoted with embedded commas, until the target length is reached.</summary>
    public static string Csv(int targetLength)
    {
        Random random = new(Seed);
        StringBuilder builder = new(targetLength + CsvHeader.Length);
        builder.Append(CsvHeader);
        for (int id = 1; builder.Length < targetLength; id++)
        {
            builder.Append(LineBreak);
            AppendCsvRow(builder, random, id);
        }

        return builder.ToString();
    }

    /// <summary>A compact JSON array of flat objects until the target length is reached.</summary>
    public static string Json(int targetLength)
    {
        Random random = new(Seed);
        StringBuilder builder = new(targetLength);
        builder.Append('[');
        for (int id = 1; builder.Length < targetLength; id++)
        {
            if (id > 1)
            {
                builder.Append(',');
            }

            AppendJsonObject(builder, random, id);
        }

        builder.Append(']');
        return builder.ToString();
    }

    public static string Base64(string text)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
    }

    /// <summary>Selects whole lines spread evenly across the text.</summary>
    public static IReadOnlyList<ScriptTextSpan> LineSelections(string text, int count)
    {
        List<ScriptTextSpan> spans = new(count);
        int stride = text.Length / count;
        for (int i = 0; i < count; i++)
        {
            int start = text.IndexOf(LineBreak, i * stride) + 1;
            int end = text.IndexOf(LineBreak, start);
            if (start <= 0 || end < 0)
            {
                break;
            }

            spans.Add(new ScriptTextSpan(start, end - start));
        }

        return spans;
    }

    private static void AppendCsvRow(StringBuilder builder, Random random, int id)
    {
        string first = Pick(random, firstNames);
        string last = Pick(random, lastInitials);
        builder.Append(id.ToString(CultureInfo.InvariantCulture)).Append(',')
            .Append(first).Append(' ').Append(last).Append(',')
            .Append('"').Append(Pick(random, companies)).Append(", ").Append(Pick(random, suffixes)).Append('"').Append(',')
            .Append(Email(first, id)).Append(',')
            .Append(Amount(random)).Append(',')
            .Append(Date(random)).Append(',')
            .Append(Pick(random, cities)).Append(',')
            .Append('"').Append(Pick(random, words)).Append(", ").Append(Pick(random, words)).Append('"');
    }

    private static void AppendJsonObject(StringBuilder builder, Random random, int id)
    {
        string first = Pick(random, firstNames);
        string last = Pick(random, lastInitials);
        builder.Append("{\"id\":").Append(id.ToString(CultureInfo.InvariantCulture))
            .Append(",\"name\":\"").Append(first).Append(' ').Append(last)
            .Append("\",\"company\":\"").Append(Pick(random, companies)).Append(", ").Append(Pick(random, suffixes))
            .Append("\",\"email\":\"").Append(Email(first, id))
            .Append("\",\"amount\":").Append(Amount(random))
            .Append(",\"date\":\"").Append(Date(random))
            .Append("\",\"city\":\"").Append(Pick(random, cities))
            .Append("\",\"active\":").Append(random.Next(2) == 0 ? "true" : "false")
            .Append('}');
    }

    private static string Pick(Random random, string[] values)
    {
        return values[random.Next(values.Length)];
    }

    private static string Email(string first, int id)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{first}{id}@x.io").ToLowerInvariant();
    }

    private static string Amount(Random random)
    {
        decimal amount = (decimal)random.Next(MaxAmountCents) / CentsPerUnit;
        return amount.ToString(AmountFormat, CultureInfo.InvariantCulture);
    }

    private static string Date(Random random)
    {
        return firstDate.AddDays(random.Next(DaySpan)).ToString(DateFormat, CultureInfo.InvariantCulture);
    }
}
