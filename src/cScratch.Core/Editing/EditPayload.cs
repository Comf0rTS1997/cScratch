namespace cScratch.Core.Editing;

/// <summary>Opaque data a change carries for an embedded object, such as an image, so undo can bring it back.</summary>
public interface IEditPayload
{
    /// <summary>Cost in characters that counts against the history limits while a step holds the payload.</summary>
    long Weight { get; }
}
