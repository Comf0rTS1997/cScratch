using cScratch.Core.Scripting;

namespace cScratch.Tools;

/// <summary>A native tool as the picker sees it: script-style metadata for ranking plus its own glyph.</summary>
public sealed record ToolDefinition(ToolKind Kind, ScriptMetadata Metadata, string Glyph);
