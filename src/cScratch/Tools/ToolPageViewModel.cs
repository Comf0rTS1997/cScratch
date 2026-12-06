using System.Diagnostics;
using cScratch.Core.Tools.Barcodes;
using cScratch.Core.Tools.Crypto;
using cScratch.Core.Tools.Encodings;
using cScratch.Core.Tools.Hashing;
using CommunityToolkit.Mvvm.ComponentModel;

namespace cScratch.Tools;

/// <summary>Shared state of the tool pages: the live editor target, busy indicator, error bar, and work that ends when the page is hidden.</summary>
public abstract partial class ToolPageViewModel : ObservableObject
{
    private const string UnexpectedErrorPrefix = "Something went wrong: ";

    private CancellationTokenSource shown = new();
    private int busyCount;

    protected ToolPageViewModel(ToolTargetTracker target)
    {
        ArgumentNullException.ThrowIfNull(target);
        Target = target;
        ErrorMessage = string.Empty;
        TargetDescription = string.Empty;
        target.Changed += OnTargetTrackerChanged;
    }

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; private set; }

    [ObservableProperty]
    public partial string TargetDescription { get; private set; }

    public bool HasError => ErrorMessage.Length > 0;

    protected ToolTargetTracker Target { get; }

    /// <summary>True from Activate until Deactivate, that is while the page is visible in the workbench.</summary>
    protected bool IsActive { get; private set; }

    /// <summary>Starts following the editor; called when the workbench shows the page.</summary>
    public void Activate()
    {
        if (IsActive)
        {
            return;
        }

        IsActive = true;
        shown = new CancellationTokenSource();
        Target.Start();
        TargetDescription = Target.Description;
        OnActivated();
    }

    /// <summary>Stops following the editor and cancels background work; called when the page is hidden or replaced.</summary>
    public void Deactivate()
    {
        if (!IsActive)
        {
            return;
        }

        IsActive = false;
        shown.Cancel();
        Target.Stop();
        OnDeactivated();
    }

    protected static bool IsUserFacing(Exception exception)
    {
        return exception is CipherException or HashException or BarcodeException or ToolEncodingException or ToolClipboardException or ToolTargetException;
    }

    protected virtual void OnActivated()
    {
    }

    /// <summary>Overrides drop secrets and results that must not outlive the visible page.</summary>
    protected virtual void OnDeactivated()
    {
    }

    /// <summary>Called after the editor's selection, caret or text changed while the page is visible.</summary>
    protected virtual void OnTargetChanged()
    {
    }

    protected void ShowError(string message)
    {
        ErrorMessage = message;
    }

    protected void ClearError()
    {
        ErrorMessage = string.Empty;
    }

    /// <summary>Runs work until the page is hidden, showing its failures in the error bar instead of letting them escape.</summary>
    protected Task RunReportedAsync(Func<CancellationToken, Task> work)
    {
        return RunReportedAsync(work, shown.Token);
    }

    /// <summary>Runs work that a newer run may supersede; a superseded run neither reports nor clears errors.</summary>
    protected async Task RunReportedAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        SetBusy(true);
        try
        {
            ClearError();
            await work(cancellationToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested)
        {
            // The result of a superseded or abandoned run is no longer wanted, whatever it was.
            Trace.TraceInformation($"Cancelled tool run ended with {exception.GetType().Name}.");
        }
        catch (Exception exception) when (IsUserFacing(exception))
        {
            ShowError(exception.Message);
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
            ShowError(UnexpectedErrorPrefix + exception.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>Runs quick work on the UI thread, showing its failures in the error bar.</summary>
    protected void RunReported(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        try
        {
            ClearError();
            work();
        }
        catch (Exception exception) when (IsUserFacing(exception))
        {
            ShowError(exception.Message);
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
            ShowError(UnexpectedErrorPrefix + exception.Message);
        }
    }

    private void OnTargetTrackerChanged(object? sender, EventArgs e)
    {
        TargetDescription = Target.Description;
        OnTargetChanged();
    }

    private void SetBusy(bool busy)
    {
        busyCount += busy ? 1 : -1;
        IsBusy = busyCount > 0;
    }
}
