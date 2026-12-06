using cScratch.Editor;
using cScratch.Images;
using cScratch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Windows.Storage.Streams;

namespace cScratch.ViewModels;

/// <summary>The Edit menu commands and Insert image, which act on the editor; the shortcut keys themselves belong to the editor.</summary>
public sealed partial class EditMenuViewModel : ObservableObject
{
    private readonly IEditorHost editorHost;
    private readonly IImageFilePicker imagePicker;
    private readonly IImageReadService imageReadService;
    private readonly ShellAvailability availability;
    private readonly StatusBarViewModel status;
    private IEditorEditActions? editActions;

    public EditMenuViewModel(
        IEditorHost editorHost,
        IImageFilePicker imagePicker,
        IImageReadService imageReadService,
        ShellAvailability availability,
        StatusBarViewModel status)
    {
        this.editorHost = editorHost;
        this.imagePicker = imagePicker;
        this.imageReadService = imageReadService;
        this.availability = availability;
        this.status = status;
        this.availability.Changed += OnAvailabilityChanged;
    }

    public void Attach(IScratchEditorSurface editorSurface)
    {
        ArgumentNullException.ThrowIfNull(editorSurface);
        editActions = editorSurface as IEditorEditActions;
        editorSurface.ImageReadRequested += OnImageReadRequested;
        NotifyCommands();
    }

    private bool CanEdit()
    {
        return availability.CanStartRun && editActions is not null;
    }

    private bool CanInsertImage()
    {
        return availability.CanStartRun;
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Undo()
    {
        RunEdit(static actions => actions.Undo());
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Redo()
    {
        RunEdit(static actions => actions.Redo());
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Cut()
    {
        RunEdit(static actions => actions.Cut());
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Copy()
    {
        RunEdit(static actions => actions.Copy());
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void Paste()
    {
        RunEdit(static actions => actions.Paste());
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void SelectAll()
    {
        RunEdit(static actions => actions.SelectAll());
    }

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private void AddSelection()
    {
        RunEdit(static actions => actions.AddSelection());
    }

    [RelayCommand(CanExecute = nameof(CanInsertImage))]
    private Task InsertImageAsync()
    {
        if (!CanInsertImage())
        {
            return Task.CompletedTask;
        }

        return status.RunAndReportAsync(PickAndInsertImageAsync);
    }

    private void RunEdit(Action<IEditorEditActions> edit)
    {
        if (!CanEdit() || editActions is not { } actions)
        {
            return;
        }

        status.RunAndReport(() => edit(actions));
    }

    private async Task PickAndInsertImageAsync()
    {
        IRandomAccessStream? stream = await imagePicker.PickImageAsync();
        if (stream is null)
        {
            return;
        }

        using (stream)
        {
            await editorHost.Surface.InsertImageAsync(stream);
        }
    }

    private void NotifyCommands()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
        CutCommand.NotifyCanExecuteChanged();
        CopyCommand.NotifyCanExecuteChanged();
        PasteCommand.NotifyCanExecuteChanged();
        SelectAllCommand.NotifyCanExecuteChanged();
        AddSelectionCommand.NotifyCanExecuteChanged();
        InsertImageCommand.NotifyCanExecuteChanged();
    }

    private void OnAvailabilityChanged(object? sender, EventArgs e)
    {
        NotifyCommands();
    }

    private void OnImageReadRequested(object? sender, ScratchEditorImage image)
    {
        status.RunAndReport(() => imageReadService.ShowImage(image));
    }
}
