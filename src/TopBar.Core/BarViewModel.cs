using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TopBar.Core;

public enum BarState { Idle, Compact, Expanded, Hidden }

/// <summary>One source of truth for the overlay, content, and notification area.</summary>
public sealed partial class BarViewModel : ObservableObject
{
    private bool _inside;
    private bool _previewArmed;

    public BarState State { get; private set => SetProperty(ref field, value); }

    public bool Enter()
    {
        if (_inside || State != BarState.Idle)
            return false;

        _inside = true;
        return _previewArmed = true;
    }

    public void Dwell()
    {
        if (_inside && _previewArmed && State == BarState.Idle)
            State = BarState.Compact;
        _previewArmed = false;
    }

    public void Leave()
    {
        _inside = _previewArmed = false;
        if (State == BarState.Compact)
            State = BarState.Idle;
    }

    [RelayCommand]
    public void Open()
    {
        _previewArmed = false;
        State = BarState.Expanded;
    }

    [RelayCommand]
    public void Collapse()
    {
        // A click on the up chevron must not re-arm hover until a fresh entry.
        _previewArmed = false;
        if (State != BarState.Hidden)
            State = BarState.Idle;
    }

    [RelayCommand]
    public void Hide()
    {
        _inside = _previewArmed = false;
        State = BarState.Hidden;
    }
}
