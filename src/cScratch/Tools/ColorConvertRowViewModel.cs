using cScratch.Core.Tools.Colors;
using CommunityToolkit.Mvvm.Input;

namespace cScratch.Tools;

/// <summary>One format of a converted color, with Copy and, when the host offers one, its extra action.</summary>
public sealed class ColorConvertRowViewModel
{
    public ColorConvertRowViewModel(ColorConvertEntry entry, Action<string> copy, ColorConvertOutputAction? action)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(copy);
        Name = entry.Name;
        Details = entry.Details;
        Value = entry.Value;
        HasAction = action is not null && entry.ReadsBackAsSameColor;
        ActionLabel = action?.Label ?? string.Empty;
        CopyCommand = new RelayCommand(() => copy(Value));
        ActionCommand = new RelayCommand(() => action?.Run(Value));
    }

    public string Name { get; }

    public string Details { get; }

    public string Value { get; }

    public bool HasAction { get; }

    public string ActionLabel { get; }

    public IRelayCommand CopyCommand { get; }

    public IRelayCommand ActionCommand { get; }
}
