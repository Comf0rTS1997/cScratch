namespace cScratch.Core.Editing;

/// <summary>A paragraph turned out taller or shorter than assumed; the paragraph index and both heights are in document units.</summary>
public sealed class EditParagraphHeightChangedEventArgs : EventArgs
{
    public EditParagraphHeightChangedEventArgs(int paragraph, double oldHeight, double newHeight)
    {
        Paragraph = paragraph;
        OldHeight = oldHeight;
        NewHeight = newHeight;
    }

    public int Paragraph { get; }

    public double OldHeight { get; }

    public double NewHeight { get; }
}
