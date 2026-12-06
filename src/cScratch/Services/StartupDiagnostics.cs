using System.Diagnostics;
using Microsoft.UI.Xaml;

namespace cScratch.Services;

/// <summary>For the first seconds after launch, records every first-chance exception, XAML resource and binding failure to startup.log; started only while diagnostic logs are switched on.</summary>
public sealed class StartupDiagnostics
{
    private const int MaxEntries = 200;
    private const int HexDigits = 8;

    private static readonly TimeSpan watchDuration = TimeSpan.FromSeconds(10);

    // A write that itself throws would raise another first-chance exception, so a thread records one at a time.
    [ThreadStatic]
    private static bool isRecording;

    private readonly StartupTrace trace;
    private int entryCount;
    private DebugSettings? debugSettings;

    public StartupDiagnostics(StartupTrace trace)
    {
        this.trace = trace;
    }

    public void Begin(DebugSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        debugSettings = settings;
        AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        settings.XamlResourceReferenceFailed += OnXamlResourceReferenceFailed;
        settings.BindingFailed += OnBindingFailed;
    }

    /// <summary>Unhooks the listeners after the watch time, on the UI thread because the XAML debug settings belong to it.</summary>
    public void EndAfterWatchTime(IOneShotTimer timer)
    {
        ArgumentNullException.ThrowIfNull(timer);
        timer.Elapsed += OnWatchTimeElapsed;
        timer.Start(watchDuration);
    }

    // The message is left out on purpose, because messages such as a JSON parse error quote the user's text.
    private static string DescribeException(Exception exception)
    {
        return $"{exception.GetType().FullName} 0x{exception.HResult.ToString($"X{HexDigits}")}{Environment.NewLine}{Environment.StackTrace}";
    }

    private void End()
    {
        AppDomain.CurrentDomain.FirstChanceException -= OnFirstChanceException;
        AppDomain.CurrentDomain.UnhandledException -= OnDomainUnhandledException;
        if (debugSettings is { } settings)
        {
            settings.XamlResourceReferenceFailed -= OnXamlResourceReferenceFailed;
            settings.BindingFailed -= OnBindingFailed;
            debugSettings = null;
        }

        trace.Mark("Startup diagnostics ended");
    }

    private void Record(string title, string detail)
    {
        if (isRecording || Interlocked.Increment(ref entryCount) > MaxEntries)
        {
            return;
        }

        isRecording = true;
        try
        {
            trace.Record(title, detail);
        }
        finally
        {
            isRecording = false;
        }
    }

    private void OnFirstChanceException(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
    {
        Record("First-chance exception", DescribeException(e.Exception));
    }

    private void OnDomainUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        string detail = e.ExceptionObject is Exception exception ? DescribeException(exception) : e.ExceptionObject.ToString() ?? string.Empty;
        Record($"AppDomain unhandled exception (terminating: {e.IsTerminating})", detail);
    }

    private void OnXamlResourceReferenceFailed(DebugSettings sender, XamlResourceReferenceFailedEventArgs e)
    {
        Record("XAML resource reference failed", e.Message);
    }

    private void OnBindingFailed(object sender, BindingFailedEventArgs e)
    {
        Record("Binding failed", e.Message);
    }

    private void OnWatchTimeElapsed(object? sender, EventArgs e)
    {
        End();
    }
}
