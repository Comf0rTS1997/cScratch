using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace cScratch.Services;

/// <summary>Shows a failure from before the app was up, because there is no status message yet, and copies its details only when the user asks.</summary>
public sealed class StartupFailureReporter
{
    private const string WindowTitle = "cScratch";
    private const string HeadingText = "cScratch could not start";
    private const string CopyButtonText = "Copy details";
    private const string CopiedText = "The details are on the clipboard.";
    private const string ClipboardBusyText = "The clipboard is in use by another application. Try again.";
    private const string HeadingStyleKey = "SubtitleTextBlockStyle";
    private const double ContentPadding = 24;
    private const double ContentSpacing = 12;

    /// <summary>Shows the failure in the window that exists, or in a plain one when none does yet.</summary>
    public void Show(Exception exception, Window? existingWindow)
    {
        ArgumentNullException.ThrowIfNull(exception);
        Window window = existingWindow ?? new Window { Title = WindowTitle };
        window.Content = CreateContent(exception);
        window.Activate();
    }

    private static ScrollViewer CreateContent(Exception exception)
    {
        TextBlock copyResult = new() { TextWrapping = TextWrapping.Wrap };
        Button copyButton = new() { Content = CopyButtonText };
        copyButton.Click += (_, _) => CopyDetails(exception, copyResult);

        StackPanel panel = new() { Padding = new Thickness(ContentPadding), Spacing = ContentSpacing };
        panel.Children.Add(new TextBlock { Text = HeadingText, Style = (Style)Application.Current.Resources[HeadingStyleKey] });
        panel.Children.Add(new TextBlock { Text = exception.Message, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
        panel.Children.Add(copyButton);
        panel.Children.Add(copyResult);
        return new ScrollViewer { Content = panel };
    }

    // Copied only on this click, through the normal clipboard like the tools; flushing keeps the copy after cScratch closes.
    private static void CopyDetails(Exception exception, TextBlock copyResult)
    {
        DataPackage package = new();
        package.SetText(exception.ToString());
        try
        {
            Clipboard.SetContent(package);
            Clipboard.Flush();
            copyResult.Text = CopiedText;
        }
        catch (COMException)
        {
            copyResult.Text = ClipboardBusyText;
        }
    }
}
