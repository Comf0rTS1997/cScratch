namespace cScratch.Tests.Privacy;

/// <summary>A P/Invoke declared in our code.</summary>
/// <param name="DeclaringType">Outermost type that declares the import.</param>
/// <param name="Module">Native module, lower case and without the .dll suffix.</param>
/// <param name="EntryPoint">Exported function name.</param>
internal sealed record PrivacyNativeImport(string DeclaringType, string Module, string EntryPoint)
{
    private const string ModuleSeparator = "!";
    private const string Arrow = " -> ";

    public string Describe()
    {
        return DeclaringType + Arrow + Module + ModuleSeparator + EntryPoint;
    }
}
