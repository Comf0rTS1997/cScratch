using System.ComponentModel;
using cScratch.Core.Syntax;
using cScratch.FileDrop;
using cScratch.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace cScratch.Editor;

/// <summary>Creates the editor in the main window's slot and keeps it in step with the View settings.</summary>
public sealed class CanvasEditorPresenter
{
    private const string AlreadyAttachedMessage = "The editor slot is already attached.";

    private readonly ViewMenuViewModel view;
    private readonly ISyntaxHighlighter highlighter;
    private readonly IFileDropReader fileDropReader;
    private CanvasEditor? editor;

    public CanvasEditorPresenter(ViewMenuViewModel view, ISyntaxHighlighter highlighter, IFileDropReader fileDropReader)
    {
        this.view = view;
        this.highlighter = highlighter;
        this.fileDropReader = fileDropReader;
    }

    /// <summary>Raised when the editor control the presenter created has loaded.</summary>
    public event EventHandler? EditorLoaded;

    /// <summary>Shows a new editor with the stored view settings in the slot, follows the settings from here on and returns the surface the shell attaches to.</summary>
    public IScratchEditorSurface Attach(Grid editorSlot)
    {
        ArgumentNullException.ThrowIfNull(editorSlot);
        if (editor is not null)
        {
            throw new InvalidOperationException(AlreadyAttachedMessage);
        }

        CanvasEditor created = new(fileDropReader);
        ApplyViewSettings(created);
        created.Loaded += OnEditorLoaded;
        editorSlot.Children.Add(created);
        editor = created;
        view.PropertyChanged += OnViewPropertyChanged;
        return created;
    }

    private void ApplyViewSettings(CanvasEditor target)
    {
        target.Highlighter = highlighter;
        target.EditorFont = view.EditorFont;
        target.TabLayout = view.TabLayout;
        target.IsLineNumberGutterEnabled = view.ShowLineNumbers;
        target.IsWordWrapEnabled = view.WordWrap;
        target.ShowInvisibles = view.ShowInvisibles;
    }

    private void ApplyChangedViewSetting(CanvasEditor target, string? propertyName)
    {
        switch (propertyName)
        {
            case nameof(ViewMenuViewModel.EditorFont):
                target.EditorFont = view.EditorFont;
                break;
            case nameof(ViewMenuViewModel.TabLayout):
                target.TabLayout = view.TabLayout;
                break;
            case nameof(ViewMenuViewModel.ShowLineNumbers):
                target.IsLineNumberGutterEnabled = view.ShowLineNumbers;
                break;
            case nameof(ViewMenuViewModel.WordWrap):
                target.IsWordWrapEnabled = view.WordWrap;
                break;
            case nameof(ViewMenuViewModel.ShowInvisibles):
                target.ShowInvisibles = view.ShowInvisibles;
                break;
        }
    }

    private void OnViewPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (editor is not null)
        {
            ApplyChangedViewSetting(editor, e.PropertyName);
        }
    }

    private void OnEditorLoaded(object sender, RoutedEventArgs e)
    {
        EditorLoaded?.Invoke(this, EventArgs.Empty);
    }
}
