namespace cScratch.Tools;

/// <summary>An extra action a host page offers on every format row, such as replacing or inserting the value in the editor.</summary>
public sealed record ColorConvertOutputAction(string Label, Action<string> Run);
