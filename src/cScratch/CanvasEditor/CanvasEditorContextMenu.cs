using cScratch.Core.Editing;
using cScratch.Icons;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace cScratch.Editor;

/// <summary>The context menu flyout: it is built once and only Apply changes which items are shown and enabled.</summary>
internal sealed class CanvasEditorContextMenu
{
    private const string SplitLabel = "Split selection here";
    private const string SplitCompareLabel = "Split and compare";
    private const string CompareLabel = "Compare selections";
    private const string ReadImageLabel = "Read codes & text";
    private const string CutAcceleratorText = "Ctrl+X";
    private const string CopyAcceleratorText = "Ctrl+C";
    private const string PasteAcceleratorText = "Ctrl+V";
    private const string SelectAllAcceleratorText = "Ctrl+A";
    private const string UndoAcceleratorText = "Ctrl+Z";
    private const string RedoAcceleratorText = "Ctrl+Y";

    private readonly CanvasEditorContextMenuCommands commands;
    private readonly Action<Action> guard;
    private readonly Func<Func<Task>, Task> guardAsync;
    private readonly List<StandardUICommand> stateCommands = new();
    private readonly AppBarButton splitButton;
    private readonly AppBarButton splitCompareButton;
    private readonly AppBarSeparator splitSeparator;
    private readonly AppBarButton compareButton;
    private readonly AppBarButton readImageButton;
    private EditContextMenuState state;
    private int? splitPosition;
    private ScratchEditorImage? image;

    public CanvasEditorContextMenu(CanvasEditorContextMenuCommands commands, Action<Action> guard, Func<Func<Task>, Task> guardAsync)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(guardAsync);
        this.commands = commands;
        this.guard = guard;
        this.guardAsync = guardAsync;
        splitButton = CreateButton(SplitLabel, new SymbolIcon(Symbol.TwoPage), () => RunWithSplitPosition(commands.Split));
        splitCompareButton = CreateButton(SplitCompareLabel, new FontIcon { Glyph = ToolIconGlyphs.Compare }, () => RunWithSplitPosition(commands.SplitAndCompare));
        splitSeparator = new AppBarSeparator { Visibility = Visibility.Collapsed };
        compareButton = CreateButton(CompareLabel, new FontIcon { Glyph = ToolIconGlyphs.Compare }, commands.Compare);
        readImageButton = CreateButton(ReadImageLabel, new SymbolIcon(Symbol.ViewAll), RunReadImage);
        Flyout = CreateFlyout();
    }

    public CommandBarFlyout Flyout { get; }

    /// <summary>Shows and enables the items for the state, with the split position and the image the commands act on.</summary>
    public void Apply(EditContextMenuState next, int? nextSplitPosition, ScratchEditorImage? nextImage)
    {
        state = next;
        splitPosition = nextSplitPosition;
        image = nextImage;
        SetVisible(splitButton, next.ShowSplit);
        SetVisible(splitCompareButton, next.ShowSplit);
        SetVisible(splitSeparator, next.ShowSplit);
        SetVisible(compareButton, next.ShowCompare);
        SetVisible(readImageButton, next.ShowReadImage);
        foreach (StandardUICommand command in stateCommands)
        {
            command.NotifyCanExecuteChanged();
        }
    }

    private static void SetVisible(UIElement element, bool isVisible)
    {
        element.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
    }

    private CommandBarFlyout CreateFlyout()
    {
        // The items are a menu, so they stay expanded instead of hiding behind the overflow button.
        CommandBarFlyout flyout = new() { AlwaysExpanded = true };
        flyout.PrimaryCommands.Add(CreateCommandButton(StandardUICommandKind.Cut, CutAcceleratorText, commands.Cut, current => current.CanCut));
        flyout.PrimaryCommands.Add(CreateCommandButton(StandardUICommandKind.Copy, CopyAcceleratorText, commands.Copy, current => current.CanCopy));
        flyout.PrimaryCommands.Add(CreateCommandButton(StandardUICommandKind.Paste, PasteAcceleratorText, RunPaste, current => current.CanPaste));
        flyout.SecondaryCommands.Add(splitButton);
        flyout.SecondaryCommands.Add(splitCompareButton);
        flyout.SecondaryCommands.Add(splitSeparator);
        flyout.SecondaryCommands.Add(compareButton);
        flyout.SecondaryCommands.Add(CreateCommandButton(StandardUICommandKind.Undo, UndoAcceleratorText, commands.Undo, current => current.CanUndo));
        flyout.SecondaryCommands.Add(CreateCommandButton(StandardUICommandKind.Redo, RedoAcceleratorText, commands.Redo, current => current.CanRedo));
        flyout.SecondaryCommands.Add(readImageButton);
        flyout.SecondaryCommands.Add(CreateCommandButton(StandardUICommandKind.SelectAll, SelectAllAcceleratorText, commands.SelectAll, current => current.CanSelectAll));
        return flyout;
    }

    private AppBarButton CreateButton(string label, IconElement icon, Action execute)
    {
        AppBarButton button = new()
        {
            Label = label,
            Icon = icon,
            Visibility = Visibility.Collapsed,
        };
        button.Click += (_, _) => guard(execute);
        return button;
    }

    private AppBarButton CreateCommandButton(StandardUICommandKind kind, string acceleratorText, Action execute, Func<EditContextMenuState, bool> canExecute)
    {
        StandardUICommand command = new(kind);
        command.ExecuteRequested += (_, _) => guard(execute);
        command.CanExecuteRequested += (_, args) => args.CanExecute = canExecute(state);
        stateCommands.Add(command);
        AppBarButton button = new() { Command = command };

        // The editor's key handler already owns these shortcuts; the accelerators copied from the command would run them twice.
        button.KeyboardAccelerators.Clear();
        button.KeyboardAcceleratorTextOverride = acceleratorText;
        return button;
    }

    private void RunWithSplitPosition(Action<int> split)
    {
        if (splitPosition is { } position)
        {
            split(position);
        }
    }

    private void RunReadImage()
    {
        if (image is { } target)
        {
            commands.ReadImage(target);
        }
    }

    // The task never faults because GuardAsync reports failures itself, so it is safe to leave unobserved.
    private void RunPaste()
    {
        _ = guardAsync(commands.Paste);
    }
}
