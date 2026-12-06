using System.Diagnostics;
using System.Globalization;
using System.Text;
using cScratch.Core.Diff;
using cScratch.Core.Editing;
using cScratch.Core.FileDrop;
using cScratch.Core.Scripting;
using cScratch.Core.Search;
using cScratch.Core.Settings;
using cScratch.Core.Syntax;
using cScratch.Core.Tools.ByteText;
using cScratch.Editor;
using cScratch.FileDrop;
using cScratch.Find;
using cScratch.Services;
using cScratch.Settings;
using cScratch.Shell;
using cScratch.ViewModels;
using cScratch.Workbench;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace cScratch;

/// <summary>Composition root: builds the service graph and runs the startup sequence.</summary>
public partial class App : Application
{
    private const string AppDataFolderName = "cScratch";
    private const string SettingsFileName = "settings.json";
    private const string LogsFolderName = "logs";
    private const string BuiltInScriptsFolderName = "Scripts";
    private const string StartupSource = "Startup";
    private const string UnhandledSource = "Unhandled";
    private const string StartupFailureUiSource = "Startup failure screen";
    private const string UnobservedStartupSource = "Unobserved task (startup)";
    private const string SettingsSource = "Settings";
    private const string LeftoverLogsSource = "Delete leftover logs";
    private const string CrashDumpPolicySource = "Crash dump policy";

    private static readonly TimeSpan FlushTimeout = TimeSpan.FromSeconds(2);

    private readonly AppSettingsJsonStore settingsStore;
    private readonly StartupTrace trace;
    private readonly AppLog appLog;
    private readonly StartupDiagnostics diagnostics;
    private readonly StartupFailureReporter startupFailures = new();
    private readonly bool saveDiagnosticLogs;
    private ServiceProvider? services;
    private Window? startupWindow;
    private DispatcherQueue? uiQueue;
    private DispatcherQueueOneShotTimer? watchTimer;

    // Set once the window is up; before that an unhandled failure means the app could not start.
    private AppFailureReporter? failureReporter;

    public App()
    {
        string appDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppDataFolderName);
        string logsFolder = Path.Combine(appDataFolder, LogsFolderName);
        settingsStore = new AppSettingsJsonStore(Path.Combine(appDataFolder, SettingsFileName));

        // Reading creates no file, so the logging choice is known before anything could be written.
        saveDiagnosticLogs = ReadSaveDiagnosticLogs();
        appLog = new AppLog(logsFolder, settingsStore, saveDiagnosticLogs);
        ApplyPrivacyDefaults();
        trace = new StartupTrace(logsFolder, saveDiagnosticLogs);
        trace.Mark("App ctor start");
        diagnostics = new StartupDiagnostics(trace);

        // Hooked before InitializeComponent, so a failure while App.xaml loads is seen too.
        if (saveDiagnosticLogs)
        {
            diagnostics.Begin(DebugSettings);
        }

#if DEBUG
        DebugSettings.LayoutCycleTracingLevel = LayoutCycleTracingLevel.High;
#endif
        UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        InitializeComponent();
        trace.Mark("App ctor end");
    }

    // A settings file that cannot be read counts as "off", which is the private choice.
    private bool ReadSaveDiagnosticLogs()
    {
        try
        {
            return settingsStore.Load().SaveDiagnosticLogs;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // Nothing is saved without the user's say-so: leftovers of older versions go, and crash dumps leave out heap memory.
    private void ApplyPrivacyDefaults()
    {
        if (settingsStore.LoadProblem is { } problem)
        {
            appLog.WriteFailure(SettingsSource, new InvalidDataException(problem));
        }

        if (!saveDiagnosticLogs)
        {
            DeleteLeftoverLogs();
        }

        try
        {
            new CrashDumpPolicy().Apply();
        }
        catch (InvalidOperationException failure)
        {
            appLog.WriteFailure(CrashDumpPolicySource, failure);
        }
    }

    private void DeleteLeftoverLogs()
    {
        try
        {
            appLog.DeleteSavedLogs();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            appLog.WriteFailure(LeftoverLogsSource, failure);
        }
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        trace.Mark("OnLaunched start");
        MainViewModel mainViewModel;
        try
        {
            mainViewModel = StartUp();
        }
        catch (Exception exception)
        {
            // This is the top of the launch: the failure is logged and shown, and the app stays up only to report it.
            ReportStartupFailure(exception);
            return;
        }

        await mainViewModel.InitializeAsync();
        trace.Mark("InitializeAsync done");
    }

    private MainViewModel StartUp()
    {
        DispatcherQueue queue = DispatcherQueue.GetForCurrentThread() ?? throw new InvalidOperationException("The launch is not on a UI thread.");
        uiQueue = queue;
        watchTimer = new DispatcherQueueOneShotTimer(queue);
        diagnostics.EndAfterWatchTime(watchTimer);

        services = BuildServices(appLog, trace, settingsStore);
        trace.Mark("Services built");
        MainWindow window = services.GetRequiredService<MainWindow>();
        startupWindow = window;
        trace.Mark("MainWindow created");
        services.GetRequiredService<MainWindowHost>().Attach(window);

        AppSettings settings = services.GetRequiredService<IAppSettingsStore>().Load();
        trace.Mark("Settings loaded");
        services.GetRequiredService<IThemeService>().Apply(settings.ColorScheme);
        trace.Mark("Theme applied");
        services.GetRequiredService<WindowPlacementService>().Initialize(settings.RememberWindowLayout ? settings.WindowPlacement : null);
        trace.Mark("Window placement applied");
        trace.Mark("Before Activate");
        window.Activate();
        trace.Mark("After Activate");
        failureReporter = services.GetRequiredService<AppFailureReporter>();
        return services.GetRequiredService<MainViewModel>();
    }

    private void ReportStartupFailure(Exception exception)
    {
        // Written to disk before any UI is touched, because the process may not survive the next call.
        appLog.WriteFailureNow(StartupSource, exception);
        trace.Record("Startup failure", exception.ToString());
        ShowStartupFailureDeferred(exception);
    }

    // Queued at low priority, so the failure screen never replaces content from inside the handler that is still running.
    private void ShowStartupFailureDeferred(Exception exception)
    {
        DispatcherQueue? queue = uiQueue ?? DispatcherQueue.GetForCurrentThread();
        if (queue is null || !queue.TryEnqueue(DispatcherQueuePriority.Low, () => ShowStartupFailure(exception)))
        {
            trace.Mark("The startup failure could not be shown: there is no UI queue");
        }
    }

    private void ShowStartupFailure(Exception exception)
    {
        try
        {
            startupFailures.Show(exception, startupWindow);
        }
        catch (Exception screenFailure)
        {
            // The window could not even show the error, so the log is all that is left and there is nothing to keep running for.
            appLog.WriteFailureNow(StartupFailureUiSource, screenFailure);
            Exit();
        }
    }

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        // Written to disk before any UI is touched, because the process may not survive the next call.
        appLog.WriteFailureNow(UnhandledSource, e.Exception);
        trace.Record("Unhandled exception", e.Exception.ToString());
        if (failureReporter is null)
        {
            // The app cannot run, so it stays up only to say why; the log file keeps the details.
            Debug.WriteLine($"Unhandled exception during startup: {e.Exception}");
            ShowStartupFailureDeferred(e.Exception);
            e.Handled = true;
            return;
        }

        e.Handled = failureReporter.TryReportUnhandled(e.Exception);
        if (!e.Handled)
        {
            // The process ends now, so queued log lines are flushed before it does.
            appLog.TryFlush(FlushTimeout);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        if (failureReporter is null)
        {
            Debug.WriteLine($"Unobserved task exception during startup: {e.Exception}");
            appLog.WriteFailureNow(UnobservedStartupSource, e.Exception);
        }
        else
        {
            failureReporter.ReportUnobserved(e.Exception);
        }

        e.SetObserved();
    }

    private static ServiceProvider BuildServices(IAppLog appLog, StartupTrace trace, IAppSettingsStore settingsStore)
    {
        ServiceCollection collection = new();
        collection.AddSingleton(appLog);
        collection.AddSingleton(trace);
        collection.AddSingleton(settingsStore);
        AddCoreServices(collection);
        AddShellServices(collection);
        AddViewModels(collection);
        collection.AddWorkbenchAndTools();
        collection.AddSettingsHelpComparePages();
        collection.AddSingleton<MainWindow>();
        return collection.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    private static void AddCoreServices(IServiceCollection collection)
    {
        collection.AddSingleton(new ScriptPaths(Path.Combine(AppContext.BaseDirectory, BuiltInScriptsFolderName)));

        // One search instance ranks both the script-only and the mixed script-and-tool picker queries.
        collection.AddSingleton<FuseScriptSearch>();
        collection.AddSingleton<IScriptSearch>(provider => provider.GetRequiredService<FuseScriptSearch>());
        collection.AddSingleton<IMetadataSearch>(provider => provider.GetRequiredService<FuseScriptSearch>());
        collection.AddSingleton<IScriptManager, ScriptManager>();
        collection.AddSingleton<ISyntaxHighlighter, SyntaxLexer>();
        collection.AddSingleton<ITextDiffer, TextDiffer>();
        collection.AddSingleton<ITextFinder, TextFinder>();
        collection.AddSingleton(CreateFileDropDecoder());
    }

    // The system ANSI code page decodes files that are not UTF-8; UTF-8 itself would add nothing, so Windows-1252 stands in for it.
    private static FileDropDecoder CreateFileDropDecoder()
    {
        int ansiCodePage = CultureInfo.CurrentCulture.TextInfo.ANSICodePage;
        Encoding? legacy = CodePagesEncodingProvider.Instance.GetEncoding(ansiCodePage);
        if (legacy is null || legacy.CodePage == ByteTextEncodingCatalog.Utf8CodePage)
        {
            legacy = CodePagesEncodingProvider.Instance.GetEncoding(ByteTextEncodingCatalog.Windows1252CodePage)
                ?? throw new InvalidOperationException("The Windows-1252 code page is not available.");
        }

        return new FileDropDecoder(legacy);
    }

    private static void AddShellServices(IServiceCollection collection)
    {
        // Captured here because OnLaunched runs on the UI thread.
        collection.AddSingleton(DispatcherQueue.GetForCurrentThread());
        collection.AddSingleton<IUiDispatcher, DispatcherQueueUiDispatcher>();
        collection.AddTransient<IOneShotTimer, DispatcherQueueOneShotTimer>();
        collection.AddSingleton<IScriptsFolderLauncher, ExplorerScriptsFolderLauncher>();
        collection.AddSingleton<IEditorRunGate, EditorRunGate>();
        collection.AddSingleton<IDialogHost, WindowDialogHost>();
        collection.AddSingleton<IFullWindowPageService, FullWindowPageService>();
        collection.AddSingleton<ShellAvailability>();
        collection.AddSingleton<ShellAccelerators>();
        collection.AddSingleton<AppFailureReporter>();
        collection.AddSingleton<ISystemBeep, MessageBeepSystemBeep>();
        collection.AddSingleton<IMotionSettings, SystemMotionSettings>();
        collection.AddSingleton<MainWindowHost>();
        collection.AddSingleton<IWindowHost>(provider => provider.GetRequiredService<MainWindowHost>());
        collection.AddSingleton<IEditorHost, EditorHost>();
        collection.AddSingleton<CanvasEditorPresenter>();
        collection.AddSingleton<IScriptRunner, EditorScriptRunner>();
        collection.AddSingleton<IThemeService, WindowThemeService>();
        collection.AddSingleton<IFileDropReader, FileDropReader>();
        collection.AddSingleton<IFolderPicker, WindowFolderPicker>();
        collection.AddSingleton<IImageFilePicker, WindowImageFilePicker>();
        collection.AddSingleton<IAppLifetime, WindowAppLifetime>();
        collection.AddSingleton<WindowPlacementService>();
    }

    private static void AddViewModels(IServiceCollection collection)
    {
        collection.AddSingleton<StatusBarViewModel>();

        collection.AddSingleton<PickerViewModel>();
        collection.AddSingleton<EditMenuViewModel>();
        collection.AddSingleton<FindBarViewModel>();
        collection.AddSingleton<ViewMenuViewModel>();
        collection.AddSingleton<MainViewModel>();
    }
}
