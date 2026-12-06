namespace cScratch.Core.Editing;

/// <summary>Where a position is drawn, in document coordinates: Y is the top of its row.</summary>
public readonly record struct EditLayoutPoint(int Paragraph, int Row, double X, double Y, double Height);
