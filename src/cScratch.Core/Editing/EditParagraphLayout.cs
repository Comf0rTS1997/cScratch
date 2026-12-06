namespace cScratch.Core.Editing;

/// <summary>The rows and clusters of one paragraph, laid out once; every position is counted from the start of the paragraph.</summary>
public sealed class EditParagraphLayout
{
    private readonly EditLayoutRow[] rows;
    private readonly EditLayoutCluster[] clusters;

    public EditParagraphLayout(int length, EditLayoutRow[] rows, EditLayoutCluster[] clusters)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(clusters);
        ArgumentOutOfRangeException.ThrowIfZero(rows.Length);
        Length = length;
        this.rows = rows;
        this.clusters = clusters;
        EditLayoutRow last = rows[^1];
        Height = last.Top + last.Height;
        Width = rows.Max(row => row.Width);
    }

    public int Length { get; }

    public int RowCount => rows.Length;

    public double Height { get; }

    /// <summary>Width of the widest row.</summary>
    public double Width { get; }

    public EditLayoutRow GetRow(int row)
    {
        return rows[row];
    }

    public ReadOnlySpan<EditLayoutCluster> GetClusters(int row)
    {
        return clusters.AsSpan(rows[row].FirstCluster, rows[row].ClusterCount);
    }

    /// <summary>Row that holds the character; a position at the start of a wrapped row belongs to the row before it when upstream.</summary>
    public int FindRow(int index, bool isUpstream)
    {
        int row = FindLast(rows.Length, candidate => rows[candidate].Start <= index);
        return isUpstream && row > 0 && index == rows[row].Start ? row - 1 : row;
    }

    /// <summary>Row whose vertical extent holds y, counted from the top of the paragraph; clamps to the first and last row.</summary>
    public int FindRowAtY(double y)
    {
        return FindLast(rows.Length, candidate => rows[candidate].Top <= y);
    }

    /// <summary>Left edge of the character in its row; a position inside a cluster uses the cluster's edge and one past the row uses the row's width.</summary>
    public double GetX(int row, int index)
    {
        EditLayoutRow found = rows[row];
        if (found.ClusterCount == 0 || index <= found.Start)
        {
            return 0;
        }

        if (index >= found.End)
        {
            return found.Width;
        }

        return clusters[found.FirstCluster + FindLast(found.ClusterCount, candidate => clusters[found.FirstCluster + candidate].Start <= index)].X;
    }

    /// <summary>Character index nearest to x in the row: before a cluster on its left half and after it on its right half.</summary>
    public EditHitResult HitTest(int row, double x)
    {
        EditLayoutRow found = rows[row];
        bool isLastRow = row == rows.Length - 1;
        if (found.ClusterCount == 0 || x <= clusters[found.FirstCluster].X)
        {
            return new EditHitResult(found.Start, false);
        }

        if (x >= clusters[found.FirstCluster + found.ClusterCount - 1].Right)
        {
            return new EditHitResult(found.End, !isLastRow);
        }

        EditLayoutCluster cluster = clusters[found.FirstCluster + FindLast(found.ClusterCount, candidate => clusters[found.FirstCluster + candidate].X <= x)];
        if (x < cluster.X + cluster.Width / 2)
        {
            return new EditHitResult(cluster.Start, false);
        }

        return new EditHitResult(cluster.End, cluster.End == found.End && !isLastRow);
    }

    // The predicate must hold for a prefix of the candidates; returns the last candidate it holds for, or the first when none.
    private static int FindLast(int count, Predicate<int> holds)
    {
        int low = 0;
        int high = count - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (holds(middle))
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }
}
