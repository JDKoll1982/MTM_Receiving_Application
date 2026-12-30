using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One collapsible group of saved label rows: the rows saved together in one receiving sequence.
/// </summary>
public partial class Model_PrintSavedLabelGroupViewModel : ObservableObject
{
    /// <summary>Creates the group for one saved sequence.</summary>
    /// <param name="key">The identity of the sequence.</param>
    /// <param name="isExpanded">True when the panel starts open.</param>
    /// <param name="rows">The rows in the sequence, in the order they print.</param>
    public Model_PrintSavedLabelGroupViewModel(
        string key,
        bool isExpanded,
        IEnumerable<Model_PrintSavedLabelRowViewModel> rows
    )
    {
        Key = key;
        IsExpanded = isExpanded;
        Rows = new ObservableCollection<Model_PrintSavedLabelRowViewModel>(rows);

        var firstRow = Rows.Count > 0 ? Rows[0] : null;
        PartNumberText =
            firstRow is null || string.IsNullOrWhiteSpace(firstRow.PartId)
                ? "Saved labels"
                : firstRow.PartId;
        LabelCountText = Rows.Count == 1 ? "1 label" : $"{Rows.Count} labels";

        if (firstRow?.Row.GroupTimestamp is { } timestamp)
        {
            SavedDateText = timestamp.ToString("MM/dd", CultureInfo.InvariantCulture);
            SavedTimeText = timestamp.ToString("h:mm tt", CultureInfo.InvariantCulture);
            Title = $"{PartNumberText} — {LabelCountText} · {SavedDateText} {SavedTimeText}";
        }
        else
        {
            SavedDateText = string.Empty;
            SavedTimeText = string.Empty;
            Title = $"{PartNumberText} — {LabelCountText}";
        }

        foreach (var row in Rows)
        {
            row.PropertyChanged += OnRowPropertyChanged;
        }
    }

    /// <summary>The identity of the sequence.</summary>
    public string Key { get; }

    /// <summary>The part number shown in the panel's first column.</summary>
    public string PartNumberText { get; }

    /// <summary>How many labels the panel holds, in words.</summary>
    public string LabelCountText { get; }

    /// <summary>The day the sequence was saved.</summary>
    public string SavedDateText { get; }

    /// <summary>The time the sequence was saved, in 12-hour form.</summary>
    public string SavedTimeText { get; }

    /// <summary>The heading in one sentence, used as the panel's accessible name.</summary>
    public string Title { get; }

    /// <summary>The rows in this sequence, in the order they print.</summary>
    public ObservableCollection<Model_PrintSavedLabelRowViewModel> Rows { get; }

    private bool _isApplyingSelection;

    /// <summary>
    /// True when every row in this panel is ticked; false when any row is not, including none.
    /// </summary>
    /// <remarks>
    /// The checkbox is two-state and bound two-way: the panel is either all selected or not, and a
    /// click makes every row match the checkbox's new value. The setter is idempotent and re-entrancy
    /// safe: x:Bind's two-way listener writes back every target change, including the one the binding
    /// itself makes, so during a bulk change the rows' own notifications are withheld and raised once
    /// afterwards, and a write-back that already matches the rows is ignored.
    /// </remarks>
    public bool IsSelectionChecked
    {
        get
        {
            if (Rows.Count == 0)
            {
                return false;
            }

            foreach (var row in Rows)
            {
                if (!row.IsSelected)
                {
                    return false;
                }
            }

            return true;
        }
        set
        {
            if (_isApplyingSelection || value == IsSelectionChecked)
            {
                return;
            }

            SetAllSelected(value);
        }
    }

    /// <summary>The panel checkbox state in words for a screen reader.</summary>
    public string SelectionStateDescription
    {
        get
        {
            if (IsSelectionChecked)
            {
                return "All rows selected";
            }

            foreach (var row in Rows)
            {
                if (row.IsSelected)
                {
                    return "Some rows selected";
                }
            }

            return "No rows selected";
        }
    }

    /// <summary>Whether this sequence's panel is open.</summary>
    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    /// <summary>Stops following the rows when the list is rebuilt.</summary>
    public void Detach()
    {
        foreach (var row in Rows)
        {
            row.PropertyChanged -= OnRowPropertyChanged;
        }
    }

    /// <summary>
    /// What the panel's single selection button says: it clears the panel once every row is ticked,
    /// and ticks the whole panel otherwise.
    /// </summary>
    public string SelectionToggleText => IsSelectionChecked ? "Select none" : "Select all";

    /// <summary>Ticks every row in this sequence, or clears them all when they are already ticked.</summary>
    [RelayCommand]
    private void ToggleSelection() => SetAllSelected(!IsSelectionChecked);

    private void SetAllSelected(bool selected)
    {
        if (_isApplyingSelection)
        {
            return;
        }

        _isApplyingSelection = true;

        try
        {
            foreach (var row in Rows)
            {
                if (row.IsSelected != selected)
                {
                    row.IsSelected = selected;
                }
            }
        }
        finally
        {
            _isApplyingSelection = false;
        }

        OnPropertyChanged(nameof(IsSelectionChecked));
        OnPropertyChanged(nameof(SelectionStateDescription));
        OnPropertyChanged(nameof(SelectionToggleText));
    }

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        _ = sender;

        if (_isApplyingSelection)
        {
            return;
        }

        if (args.PropertyName == nameof(Model_PrintSavedLabelRowViewModel.IsSelected))
        {
            OnPropertyChanged(nameof(IsSelectionChecked));
            OnPropertyChanged(nameof(SelectionStateDescription));
            OnPropertyChanged(nameof(SelectionToggleText));
        }
    }
}
