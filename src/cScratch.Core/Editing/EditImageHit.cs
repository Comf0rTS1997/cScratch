namespace cScratch.Core.Editing;

/// <summary>Finds the embedded object under a point of a laid-out paragraph; objects sit on the bottom edge of their row.</summary>
public static class EditImageHit
{
    public const int NoObject = -1;

    /// <summary>Paragraph-local index of the object whose rectangle holds the point, or NoObject; x counts from the left edge of the rows and y from the top of the paragraph.</summary>
    public static int Find(EditParagraphLayout layout, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(layout);
        int rowIndex = layout.FindRowAtY(y);
        EditLayoutRow row = layout.GetRow(rowIndex);
        if (y < row.Top || y >= row.Top + row.Height || row.ClusterCount == 0)
        {
            return NoObject;
        }

        ReadOnlySpan<EditLayoutCluster> clusters = layout.GetClusters(rowIndex);
        EditLayoutCluster cluster = clusters[FindLastStartingAtOrBefore(clusters, x)];
        bool isInside = cluster.Height > 0 && x >= cluster.X && x < cluster.Right && y >= row.Top + row.Height - cluster.Height;
        return isInside ? cluster.Start : NoObject;
    }

    private static int FindLastStartingAtOrBefore(ReadOnlySpan<EditLayoutCluster> clusters, double x)
    {
        int low = 0;
        int high = clusters.Length - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (clusters[middle].X <= x)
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
