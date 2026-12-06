using cScratch.Editor;

namespace cScratch.Services;

/// <summary>Gives services access to the editor once the main window has attached it.</summary>
public interface IEditorHost
{
    IScratchEditorSurface Surface { get; }

    void Attach(IScratchEditorSurface surface);
}
