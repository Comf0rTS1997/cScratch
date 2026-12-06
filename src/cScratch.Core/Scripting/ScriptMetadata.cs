namespace cScratch.Core.Scripting;

/// <summary>Values parsed from the script's leading /** { ... } **/ header block.</summary>
public sealed record ScriptMetadata(string? Name, string? Description, string? Tags, string? Author, string? Icon, double Bias);
