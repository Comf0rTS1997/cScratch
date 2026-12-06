namespace cScratch.Core.Editing;

/// <summary>Payload for the object marker at Index of a change's removed or inserted text.</summary>
public sealed record EditAttachment(int Index, IEditPayload Payload);
