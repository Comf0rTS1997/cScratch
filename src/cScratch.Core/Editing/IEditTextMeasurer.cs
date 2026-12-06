namespace cScratch.Core.Editing;

/// <summary>Measures text for the canvas editor's layout; the window implements it with the font, tests with fixed widths.</summary>
public interface IEditTextMeasurer
{
    /// <summary>Width of one space, which tabs are a multiple of.</summary>
    double SpaceWidth { get; }

    /// <summary>Height of one row of text.</summary>
    double LineHeight { get; }

    /// <summary>Appends the clusters of the text range in logical order, covering every character; the range holds no tabs and documentOffset is the document position of its first character.</summary>
    void MeasureClusters(string text, int start, int length, int documentOffset, List<EditTextCluster> clusters);
}
