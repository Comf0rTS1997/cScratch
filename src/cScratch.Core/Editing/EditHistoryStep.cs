namespace cScratch.Core.Editing;

/// <summary>What an undo or redo must apply: changes in current-text coordinates, then the selection to show.</summary>
public sealed record EditHistoryStep(IReadOnlyList<EditChange> Changes, EditSelection Selection);
