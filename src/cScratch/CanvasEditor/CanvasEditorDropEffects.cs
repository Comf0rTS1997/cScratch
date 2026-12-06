using cScratch.Core.Editing;
using Windows.ApplicationModel.DataTransfer;

namespace cScratch.Editor;

/// <summary>Converts between the operations of the shell and the effects the editor knows.</summary>
internal static class CanvasEditorDropEffects
{
    /// <summary>The copy and move in the operations; every other operation, such as a link, is ignored.</summary>
    public static EditDropEffect FromOperations(DataPackageOperation operations)
    {
        EditDropEffect effect = EditDropEffect.None;
        if (operations.HasFlag(DataPackageOperation.Copy))
        {
            effect |= EditDropEffect.Copy;
        }

        if (operations.HasFlag(DataPackageOperation.Move))
        {
            effect |= EditDropEffect.Move;
        }

        return effect;
    }

    public static DataPackageOperation ToOperations(EditDropEffect effect)
    {
        DataPackageOperation operations = DataPackageOperation.None;
        if (effect.HasFlag(EditDropEffect.Copy))
        {
            operations |= DataPackageOperation.Copy;
        }

        if (effect.HasFlag(EditDropEffect.Move))
        {
            operations |= DataPackageOperation.Move;
        }

        return operations;
    }
}
