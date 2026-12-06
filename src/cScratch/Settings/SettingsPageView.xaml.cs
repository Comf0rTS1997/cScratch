using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace cScratch.Settings;

/// <summary>The settings cards; wires the shortcut box's focus and key events and the font box's choices to the view model.</summary>
public sealed partial class SettingsPageView : UserControl
{
    public SettingsPageView(SettingsPageViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
    }

    public SettingsPageViewModel ViewModel { get; }

    private void OnShortcutGotFocus(object sender, RoutedEventArgs e)
    {
        ViewModel.BeginShortcutRecording();
    }

    private void OnShortcutLostFocus(object sender, RoutedEventArgs e)
    {
        ViewModel.EndShortcutRecording();
    }

    private void OnShortcutTapped(object sender, TappedRoutedEventArgs e)
    {
        // After Esc the box keeps focus without recording, so a tap starts it again.
        if (!ViewModel.IsRecordingShortcut)
        {
            ViewModel.BeginShortcutRecording();
        }
    }

    private void OnShortcutProcessKeyboardAccelerators(UIElement sender, ProcessKeyboardAcceleratorEventArgs args)
    {
        // The combination being recorded must not also trigger the app's own accelerator.
        args.Handled = ViewModel.IsRecordingShortcut;
    }

    private void OnShortcutPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (!ViewModel.IsRecordingShortcut)
        {
            RestartRecordingOnConfirmKey(e);
            return;
        }

        SettingsShortcutKeyReading reading = SettingsShortcutKeyReader.Read(e.Key);
        if (reading.Kind == SettingsShortcutKeyKind.Navigation)
        {
            return;
        }

        e.Handled = true;
        switch (reading)
        {
            case { Kind: SettingsShortcutKeyKind.Cancel }:
                ViewModel.EndShortcutRecording();
                break;
            case { Kind: SettingsShortcutKeyKind.Unsupported, Problem: string problem }:
                ViewModel.ReportShortcutProblem(problem);
                break;
            case { Kind: SettingsShortcutKeyKind.Chord, Chord: { } chord }:
                if (ViewModel.TryRecordShortcut(chord))
                {
                    ResetShortcutButton.Focus(FocusState.Programmatic);
                }

                break;
        }
    }

    private void OnFontFamilySelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count == 1 && e.AddedItems[0] is string family)
        {
            ViewModel.SetEditorFontFamily(family);
        }
    }

    private void OnFontFamilyTextSubmitted(ComboBox sender, ComboBoxTextSubmittedEventArgs args)
    {
        // Handled, so the box does not drop a name that is not in the list; the view model decides what is kept.
        ViewModel.SetEditorFontFamily(args.Text);
        args.Handled = true;
    }

    private void RestartRecordingOnConfirmKey(KeyRoutedEventArgs e)
    {
        if (e.Key is not (VirtualKey.Enter or VirtualKey.Space))
        {
            return;
        }

        ViewModel.BeginShortcutRecording();
        e.Handled = true;
    }
}
