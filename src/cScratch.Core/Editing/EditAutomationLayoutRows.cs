namespace cScratch.Core.Editing;

/// <summary>Gives the automation range math the rows of a layout map.</summary>
public sealed class EditAutomationLayoutRows : IEditAutomationRows
{
    private readonly EditLayoutMap layoutMap;

    public EditAutomationLayoutRows(EditLayoutMap layoutMap)
    {
        ArgumentNullException.ThrowIfNull(layoutMap);
        this.layoutMap = layoutMap;
    }

    public EditRowBounds GetRowBounds(int position)
    {
        return layoutMap.GetRowBounds(position, false);
    }
}
