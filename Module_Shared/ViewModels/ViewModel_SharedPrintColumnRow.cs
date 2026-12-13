using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// One column in the preview's visible-column list: its tick, and the moves that put it where the
/// operator wants it on the page (FR-026, FR-027).
/// </summary>
public partial class ViewModel_SharedPrintColumnRow : ObservableObject
{
    private readonly Action<string> _show;
    private readonly Action<string> _hide;
    private readonly Action<string> _moveUp;
    private readonly Action<string> _moveDown;

    // The list owns the row's membership, so the initial tick must not report itself back as a change.
    private bool _isInitialising;

    /// <summary>Creates a row for one column.</summary>
    /// <param name="key">The column's stable key.</param>
    /// <param name="header">The heading it prints.</param>
    /// <param name="isVisible">Whether it starts visible.</param>
    /// <param name="show">What to do when it is ticked.</param>
    /// <param name="hide">What to do when it is unticked.</param>
    /// <param name="moveUp">What to do when it is moved up.</param>
    /// <param name="moveDown">What to do when it is moved down.</param>
    public ViewModel_SharedPrintColumnRow(
        string key,
        string header,
        bool isVisible,
        Action<string> show,
        Action<string> hide,
        Action<string> moveUp,
        Action<string> moveDown
    )
    {
        Key = key;
        Header = header;
        _show = show ?? throw new ArgumentNullException(nameof(show));
        _hide = hide ?? throw new ArgumentNullException(nameof(hide));
        _moveUp = moveUp ?? throw new ArgumentNullException(nameof(moveUp));
        _moveDown = moveDown ?? throw new ArgumentNullException(nameof(moveDown));

        _isInitialising = true;
        try
        {
            IsVisible = isVisible;
        }
        finally
        {
            _isInitialising = false;
        }
    }

    /// <summary>The column's stable key.</summary>
    public string Key { get; }

    /// <summary>The heading it prints.</summary>
    public string Header { get; }

    /// <summary>Whether the column prints.</summary>
    [ObservableProperty]
    public partial bool IsVisible { get; set; }

    partial void OnIsVisibleChanged(bool value)
    {
        if (_isInitialising)
        {
            return;
        }

        if (value)
        {
            _show(Key);
        }
        else
        {
            _hide(Key);
        }
    }

    /// <summary>Sets the tick without telling the list, for a change the list already made.</summary>
    /// <param name="visible">Whether the column prints.</param>
    public void SetVisibilitySilently(bool visible)
    {
        if (IsVisible == visible)
        {
            return;
        }

        IsVisible = visible;
        OnPropertyChanged(nameof(IsVisible));
    }

    /// <summary>Refreshes the tick to what the list decided, after a refused hide.</summary>
    public void RestoreVisibility()
    {
        IsVisible = true;
        OnPropertyChanged(nameof(IsVisible));
    }

    /// <summary>Moves the column one place earlier.</summary>
    [RelayCommand]
    public void MoveUp() => _moveUp(Key);

    /// <summary>Moves the column one place later.</summary>
    [RelayCommand]
    public void MoveDown() => _moveDown(Key);
}
