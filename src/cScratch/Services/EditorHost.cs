using cScratch.Editor;

namespace cScratch.Services;

public sealed class EditorHost : IEditorHost
{
    private IScratchEditorSurface? surface;

    public IScratchEditorSurface Surface => surface ?? throw new InvalidOperationException("The editor has not been attached yet.");

    public void Attach(IScratchEditorSurface editorSurface)
    {
        ArgumentNullException.ThrowIfNull(editorSurface);
        if (surface is not null)
        {
            throw new InvalidOperationException("An editor is already attached.");
        }

        surface = editorSurface;
    }
}
