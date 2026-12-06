namespace cScratch.Core.Tools.Colors;

/// <summary>A 3 by 3 matrix that maps one triple of channels to another.</summary>
internal sealed class ColorConvertMatrix
{
    private const int Size = 3;

    private readonly double[] rows;

    private ColorConvertMatrix(double[] rows)
    {
        this.rows = rows;
    }

    public static ColorConvertMatrix FromRows(double[] first, double[] second, double[] third)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        ArgumentNullException.ThrowIfNull(third);
        if (first.Length != Size || second.Length != Size || third.Length != Size)
        {
            throw new ArgumentException("A color matrix has three rows of three values.");
        }

        return new ColorConvertMatrix([.. first, .. second, .. third]);
    }

    public ColorConvertTriple Multiply(ColorConvertTriple value)
    {
        return new ColorConvertTriple(Row(0, value), Row(1, value), Row(2, value));
    }

    private double Row(int row, ColorConvertTriple value)
    {
        int start = row * Size;
        return (rows[start] * value.First) + (rows[start + 1] * value.Second) + (rows[start + 2] * value.Third);
    }
}
