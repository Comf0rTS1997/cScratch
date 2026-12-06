using cScratch.Core.Scripting;
using cScratch.Editor;
using cScratch.Services;

namespace cScratch.Images;

public sealed class ImageReadInserter : IImageReadInserter
{
    private const char LineBreak = '\n';

    // The editor keeps an image as one character of text, so the insertion goes right behind it.
    private const int ImageTextLength = 1;

    private readonly IEditorHost editorHost;

    public ImageReadInserter(IEditorHost editorHost)
    {
        this.editorHost = editorHost;
    }

    /// <summary>Picks the image with the same pixels that now sits closest to where the original was.</summary>
    public static ScratchEditorImage? FindAgain(IReadOnlyList<ScratchEditorImage> candidates, ScratchEditorImage original)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(original);
        ScratchEditorImage? best = null;
        foreach (ScratchEditorImage candidate in candidates)
        {
            if (!IsSameImage(candidate, original))
            {
                continue;
            }

            if (best is null || Math.Abs(candidate.Position - original.Position) < Math.Abs(best.Position - original.Position))
            {
                best = candidate;
            }
        }

        return best;
    }

    public bool TryInsertAfter(ScratchEditorImage image, long capturedTextVersion, string text)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(text);
        IScratchEditorSurface surface = editorHost.Surface;
        if (surface.TryApplyReplacements(CreateInsertion(image, text), capturedTextVersion))
        {
            return true;
        }

        // The text changed since the capture, so the old position cannot be trusted; find the same image among all of them, whatever is selected now.
        ScratchEditorImage? current = FindAgain(surface.CaptureAllImages(), image);
        return current is not null && surface.TryApplyReplacements(CreateInsertion(current, text), surface.TextVersion);
    }

    private static bool IsSameImage(ScratchEditorImage candidate, ScratchEditorImage original)
    {
        return candidate.PixelWidth == original.PixelWidth
            && candidate.PixelHeight == original.PixelHeight
            && candidate.EncodedBytes.AsSpan().SequenceEqual(original.EncodedBytes);
    }

    private static ScriptReplacement[] CreateInsertion(ScratchEditorImage image, string text)
    {
        ScriptTextSpan span = new(image.Position + ImageTextLength, 0);
        return [new ScriptReplacement(span, LineBreak + text)];
    }
}
