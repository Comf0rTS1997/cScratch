using cScratch.Core.Editing;

namespace cScratch.Editor;

/// <summary>Finds the clusters of a row that lie within a horizontal range, so a very long row only draws what is on screen.</summary>
internal static class CanvasEditorClusterRange
{
    /// <summary>Indexes of the first and last cluster that overlap [left, right); Last is below First when none does.</summary>
    public static (int First, int Last) FindVisible(ReadOnlySpan<EditLayoutCluster> clusters, double left, double right)
    {
        int first = FindFirstEndingAfter(clusters, left);
        int last = FindFirstStartingAtOrAfter(clusters, right) - 1;
        return (first, last);
    }

    /// <summary>Index of the cluster that holds the paragraph-local character index, or the last cluster before it.</summary>
    public static int FindCluster(ReadOnlySpan<EditLayoutCluster> clusters, int index)
    {
        int low = 0;
        int high = clusters.Length - 1;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            if (clusters[middle].Start <= index)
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

    private static int FindFirstEndingAfter(ReadOnlySpan<EditLayoutCluster> clusters, double x)
    {
        int low = 0;
        int high = clusters.Length;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (clusters[middle].Right > x)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return low;
    }

    private static int FindFirstStartingAtOrAfter(ReadOnlySpan<EditLayoutCluster> clusters, double x)
    {
        int low = 0;
        int high = clusters.Length;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (clusters[middle].X >= x)
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return low;
    }
}
