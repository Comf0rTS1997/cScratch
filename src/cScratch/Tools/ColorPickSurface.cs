using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;

namespace cScratch.Tools;

/// <summary>The area the picked image is drawn in; it shows a crosshair over the image and a move cursor while the image is dragged.</summary>
public sealed partial class ColorPickSurface : Grid
{
    private readonly InputCursor pickCursor = InputSystemCursor.Create(InputSystemCursorShape.Cross);
    private readonly InputCursor panCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeAll);

    public ColorPickSurface()
    {
        ProtectedCursor = pickCursor;
    }

    public void ShowPanCursor(bool isPanning)
    {
        ProtectedCursor = isPanning ? panCursor : pickCursor;
    }
}
