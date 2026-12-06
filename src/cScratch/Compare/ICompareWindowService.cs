namespace cScratch.Compare;

/// <summary>Shows the differences between editor selections in the workbench.</summary>
public interface ICompareWindowService
{
    /// <summary>Opens the compare page, which follows the editor's selections while it is visible and stays empty while fewer than two exist.</summary>
    void Show();
}
