namespace cScratch.Core.Editing;

/// <summary>The range after a move and the signed number of units it moved, which is negative when it moved backward.</summary>
public readonly record struct EditAutomationMoveResult(EditAutomationRange Range, int UnitsMoved);
