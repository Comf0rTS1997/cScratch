using Microsoft.UI.Xaml.Controls;

namespace cScratch.Services;

public sealed class WindowDialogHost : IDialogHost
{
    private readonly IWindowHost windowHost;
    private readonly IThemeService themeService;
    private ContentDialog? openDialog;

    public WindowDialogHost(IWindowHost windowHost, IThemeService themeService)
    {
        this.windowHost = windowHost;
        this.themeService = themeService;
        this.themeService.ThemeApplied += OnThemeApplied;
    }

    public event EventHandler? IsDialogOpenChanged;

    /// <summary>Every content dialog on the main window goes through this host, so its own record is complete.</summary>
    public bool IsDialogOpen => openDialog is not null;

    public async Task<ContentDialogResult?> ShowAsync(ContentDialog dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        if (IsDialogOpen)
        {
            return null;
        }

        dialog.XamlRoot = windowHost.XamlRoot;

        // Dialogs live in the popup layer and do not inherit the window content's theme.
        dialog.RequestedTheme = themeService.RequestedTheme;
        SetOpenDialog(dialog);
        try
        {
            return await dialog.ShowAsync();
        }
        finally
        {
            SetOpenDialog(null);
        }
    }

    private void SetOpenDialog(ContentDialog? dialog)
    {
        openDialog = dialog;
        IsDialogOpenChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnThemeApplied(object? sender, EventArgs e)
    {
        if (openDialog is null)
        {
            return;
        }

        openDialog.RequestedTheme = themeService.RequestedTheme;
    }
}
