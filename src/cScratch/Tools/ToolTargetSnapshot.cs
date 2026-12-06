namespace cScratch.Tools;

/// <summary>A tool target together with the editor text version it was read at, so a result can be applied only to unchanged text.</summary>
public sealed record ToolTargetSnapshot(ToolTarget Target, long TextVersion);
