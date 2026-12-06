namespace cScratch.Core.Scripting;

public sealed class Script
{
    public Script(ScriptMetadata metadata, string code, string filePath, bool isBuiltIn)
    {
        Metadata = metadata;
        Code = code;
        FilePath = filePath;
        IsBuiltIn = isBuiltIn;
    }

    public ScriptMetadata Metadata { get; }

    public string Code { get; }

    public string FilePath { get; }

    public bool IsBuiltIn { get; }
}
