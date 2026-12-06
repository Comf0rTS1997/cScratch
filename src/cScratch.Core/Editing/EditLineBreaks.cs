namespace cScratch.Core.Editing;

/// <summary>Brings the line breaks of pasted, dropped or scripted text to the '\n' the editor text uses.</summary>
public static class EditLineBreaks
{
    private const char LineFeed = '\n';
    private const char CarriageReturn = '\r';
    private const string LineFeedText = "\n";
    private const string CarriageReturnLineFeed = "\r\n";

    /// <summary>Converts "\r\n" and lone '\r' line breaks to '\n'.</summary>
    public static string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!text.Contains(CarriageReturn))
        {
            return text;
        }

        return text.Replace(CarriageReturnLineFeed, LineFeedText).Replace(CarriageReturn, LineFeed);
    }
}
