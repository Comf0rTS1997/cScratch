using System.Collections.Concurrent;
using System.Text;
using cScratch.Core.Scripting;
using cScratch.Core.Settings;

namespace cScratch.Tests.Scripting;

/// <summary>A ScriptManager wired to fakes that records every posted message.</summary>
internal sealed class ScriptTestHost
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(ScriptManager.DefaultTimeoutSeconds);

    private readonly ConcurrentQueue<ScriptMessage> messages = new();

    public ScriptTestHost(string builtInFolder, string? userFolder, TimeSpan timeout)
    {
        Settings = new ScriptTestSettingsStore(AppSettings.Default with { UserScriptsFolder = userFolder });
        Search = new ScriptTestSearch();
        Manager = new ScriptManager(new ScriptPaths(builtInFolder), Settings, Search, timeout);
        Manager.MessagePosted += (_, message) => messages.Enqueue(message);
    }

    public ScriptManager Manager { get; }

    public ScriptTestSettingsStore Settings { get; }

    public ScriptTestSearch Search { get; }

    public IReadOnlyList<ScriptMessage> Messages => [.. messages];

    public static ScriptTestHost ForBuiltIns()
    {
        return new ScriptTestHost(ScriptTestPaths.BuiltInFolder, null, DefaultTimeout);
    }

    public static string Apply(string text, ScriptRunResult result)
    {
        StringBuilder builder = new();
        int position = 0;
        foreach (ScriptReplacement replacement in result.Replacements)
        {
            builder.Append(text, position, replacement.Span.Start - position);
            builder.Append(replacement.NewText);
            position = replacement.Span.End;
        }

        builder.Append(text, position, text.Length - position);
        return builder.ToString();
    }

    public void ClearMessages()
    {
        messages.Clear();
    }

    public Script GetScript(string name)
    {
        return Manager.Scripts.Single(script => script.Metadata.Name == name);
    }

    public Task<ScriptRunResult> RunAsync(string name, string text)
    {
        return Manager.RunAsync(GetScript(name), new ScriptInput(text, [], text.Length));
    }

    public async Task<string> RunOnTextAsync(string name, string text)
    {
        ScriptRunResult result = await RunAsync(name, text);
        return Apply(text, result);
    }
}

internal static class ScriptTestPaths
{
    private const string ScriptsFolderName = "Scripts";
    private const string LibraryFolderName = "lib";

    public static string BuiltInFolder => Path.Combine(AppContext.BaseDirectory, ScriptsFolderName);

    public static string LibraryFolder => Path.Combine(BuiltInFolder, LibraryFolderName);
}
