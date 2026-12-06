namespace cScratch.Core.Tools;

/// <summary>A selectable value paired with the label a dialog shows for it.</summary>
public sealed record ToolOption<T>(T Value, string DisplayName);
