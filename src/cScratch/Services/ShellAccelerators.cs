using System.ComponentModel;
using System.Windows.Input;
using cScratch.Core.Settings;
using cScratch.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace cScratch.Services;

/// <summary>Registers every shell shortcut on the window root, because accelerators on items inside a closed menu never fire.</summary>
public sealed class ShellAccelerators
{
    // VirtualKey has no named member for VK_OEM_COMMA.
    private const VirtualKey CommaKey = (VirtualKey)0xBC;

    private const VirtualKeyModifiers ControlShift = VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift;

    private const string ShortcutSource = "Shortcut registration";

    private readonly StatusBarViewModel status;
    private KeyboardAccelerator? configuredPickerAccelerator;
    private UIElement? root;
    private MainViewModel? viewModel;

    public ShellAccelerators(StatusBarViewModel status)
    {
        this.status = status;
    }

    public void Attach(UIElement rootElement, MainViewModel mainViewModel)
    {
        ArgumentNullException.ThrowIfNull(rootElement);
        ArgumentNullException.ThrowIfNull(mainViewModel);
        if (root is not null)
        {
            throw new InvalidOperationException("The shell shortcuts are already attached.");
        }

        root = rootElement;
        viewModel = mainViewModel;
        AddScriptAndWindowAccelerators(rootElement, mainViewModel);
        AddToolAccelerators(rootElement, mainViewModel);
        RegisterPickerAccelerators(rootElement, mainViewModel);
        mainViewModel.Picker.PropertyChanged += OnPickerPropertyChanged;
    }

    private static KeyboardAccelerator Add(UIElement element, VirtualKey key, VirtualKeyModifiers modifiers, ICommand command)
    {
        KeyboardAccelerator accelerator = new() { Key = key, Modifiers = modifiers };
        accelerator.Invoked += (sender, args) => Invoke(command, args);
        element.KeyboardAccelerators.Add(accelerator);
        return accelerator;
    }

    private static void Invoke(ICommand command, KeyboardAcceleratorInvokedEventArgs args)
    {
        // Handled either way, so a shortcut that is blocked right now does not fall through to the editor.
        args.Handled = true;
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }

    private static void AddScriptAndWindowAccelerators(UIElement element, MainViewModel mainViewModel)
    {
        Add(element, VirtualKey.N, VirtualKeyModifiers.Control, mainViewModel.ClearCommand);
        Add(element, VirtualKey.B, ControlShift, mainViewModel.ReExecuteLastScriptCommand);
        Add(element, VirtualKey.R, ControlShift, mainViewModel.ReloadScriptsCommand);
        Add(element, CommaKey, VirtualKeyModifiers.Control, mainViewModel.OpenSettingsCommand);
        Add(element, VirtualKey.F, VirtualKeyModifiers.Control, mainViewModel.OpenFindCommand);

        // The match commands only run while the find bar has results, so F3 does nothing otherwise.
        Add(element, VirtualKey.F3, VirtualKeyModifiers.None, mainViewModel.Find.NextCommand);
        Add(element, VirtualKey.F3, VirtualKeyModifiers.Shift, mainViewModel.Find.PreviousCommand);
    }

    private void AddToolAccelerators(UIElement element, MainViewModel mainViewModel)
    {
        foreach (ToolMenuEntry entry in mainViewModel.ToolEntries)
        {
            if (entry.Shortcut is not { } shortcut)
            {
                continue;
            }

            if (!AppKeyChordConverter.TryConvert(shortcut, out VirtualKey key, out VirtualKeyModifiers modifiers))
            {
                status.ShowFailure(ShortcutSource, new InvalidOperationException($"The {entry.Name} shortcut {shortcut.ToDisplayString()} isn't a known key."));
                continue;
            }

            Add(element, key, modifiers, entry.Command);
        }
    }

    // The alternate shortcut stays as an extra so the picker opens whatever the user configures or an input method takes.
    private void RegisterPickerAccelerators(UIElement element, MainViewModel mainViewModel)
    {
        AppKeyChord alternate = PickerViewModel.AlternateShortcut;
        if (AppKeyChordConverter.TryConvert(alternate, out VirtualKey key, out VirtualKeyModifiers modifiers))
        {
            Add(element, key, modifiers, mainViewModel.OpenPickerCommand);
        }
        else
        {
            status.ShowFailure(ShortcutSource, new InvalidOperationException($"The picker shortcut {alternate.ToDisplayString()} isn't a known key."));
        }

        RegisterConfiguredPickerAccelerator(element, mainViewModel);
    }

    private void RegisterConfiguredPickerAccelerator(UIElement element, MainViewModel mainViewModel)
    {
        if (configuredPickerAccelerator is not null)
        {
            element.KeyboardAccelerators.Remove(configuredPickerAccelerator);
            configuredPickerAccelerator = null;
        }

        AppKeyChord shortcut = mainViewModel.Picker.Shortcut;
        if (shortcut.Equals(PickerViewModel.AlternateShortcut))
        {
            return;
        }

        if (!AppKeyChordConverter.TryConvert(shortcut, out VirtualKey key, out VirtualKeyModifiers modifiers))
        {
            status.ShowFailure(ShortcutSource, new InvalidOperationException($"The picker shortcut {shortcut.ToDisplayString()} isn't a known key."));
            return;
        }

        configuredPickerAccelerator = Add(element, key, modifiers, mainViewModel.OpenPickerCommand);
    }

    private void OnPickerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(PickerViewModel.Shortcut) || root is null || viewModel is null)
        {
            return;
        }

        RegisterConfiguredPickerAccelerator(root, viewModel);
    }
}
