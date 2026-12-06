namespace cScratch.Core.Syntax;

public readonly record struct SyntaxSpan(int Start, int Length, SyntaxTokenType Type);
