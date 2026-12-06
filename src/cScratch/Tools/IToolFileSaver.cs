namespace cScratch.Tools;

/// <summary>Asks the user where to save a tool result and writes it there.</summary>
public interface IToolFileSaver
{
    /// <summary>Returns false when the user cancels the save picker.</summary>
    Task<bool> SavePngAsync(byte[] png, string suggestedFileName);
}
