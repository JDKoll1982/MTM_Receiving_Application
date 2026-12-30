using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// Selection: how many skids the operator holds, what they contain, and the one routine every entry
/// point writes through.
/// </summary>
/// <remarks>
/// The selection is read from <see cref="Model_ReceivingLoad.IsSelected"/> across the full load
/// collection, never from the grid. The grid only knows the visible page, so reading it would drop
/// every tick made before a page change and the count would not be the count.
/// </remarks>
public partial class ViewModel_Receiving_EditMode
{
    [ObservableProperty]
    public partial Model_ReceivingBatchSelectionSummary SelectionSummary { get; set; } = Model_ReceivingBatchSelectionSummary.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectionCountText))]
    public partial string SelectionSummaryText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.SelectionSummary
    );

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectionPartsText))]
    public partial string SelectionPartsCountText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.SelectionPartsCount
    );

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectionLocationsText))]
    public partial string SelectionLocationsCountText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.SelectionLocationsCount
    );

    [ObservableProperty]
    public partial string SelectAllMatchingText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.SelectAllMatching
    );

    [ObservableProperty]
    public partial string PrintReportButtonText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.PrintReport
    );

    [ObservableProperty]
    public partial string ReprintLabelsButtonText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReprintLabels
    );

    [ObservableProperty]
    public partial string ClearSelectionButtonText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.Clear
    );

    [ObservableProperty]
    public partial string SelectAllMatchingTitleText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.SelectAllMatchingTitle
    );

    [ObservableProperty]
    public partial string CancelText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.Cancel
    );

    /// <summary>The accessible name for the select-page checkbox, from settings.</summary>
    [ObservableProperty]
    public partial string SelectPageAccessibleText { get; set; } = DefaultText(
        Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.SelectPageAccessible
    );

    /// <summary>True when at least one skid is ticked.</summary>
    public bool HasSelection => SelectionSummary.Count > 0;

    /// <summary>The count and combined total, in one line.</summary>
    public string SelectionCountText =>
        string.Format(
            CultureInfo.CurrentCulture,
            SelectionSummaryText,
            SelectionSummary.Count,
            SelectionSummary.CombinedTotal.ToString("N0", CultureInfo.CurrentCulture)
        );

    /// <summary>A single part reads as that part; several read as a count.</summary>
    public string SelectionPartsText =>
        DescribeDistinct(
            SelectionSummary.DistinctParts,
            string.Format(CultureInfo.CurrentCulture, SelectionPartsCountText, SelectionSummary.DistinctParts.Count)
        );

    /// <summary>A single location reads as that location; several read as a count.</summary>
    public string SelectionLocationsText =>
        DescribeDistinct(
            SelectionSummary.DistinctLocations,
            string.Format(CultureInfo.CurrentCulture, SelectionLocationsCountText, SelectionSummary.DistinctLocations.Count)
        );

    /// <summary>The parts behind a count, for the details tooltip.</summary>
    public string SelectionPartsDetail => string.Join(", ", SelectionSummary.DistinctParts);

    /// <summary>The locations behind a count, for the details tooltip.</summary>
    public string SelectionLocationsDetail => string.Join(", ", SelectionSummary.DistinctLocations);

    /// <summary>How many rows the explicit select-all-matching action would add.</summary>
    public int SelectAllMatchingCount =>
        _filteredLoads.Count(load => !load.IsSelected && !_deletedLoads.Contains(load));

    /// <summary>What the select-all-matching action will do, stated before it does it.</summary>
    public string SelectAllMatchingDescription =>
        string.Format(
            CultureInfo.CurrentCulture,
            SelectAllMatchingText,
            SelectAllMatchingCount
        );

    /// <summary>The filter the select-all-matching action would honour, in words.</summary>
    public string CurrentFilterSummary
    {
        get
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                parts.Add($"\"{SearchText}\"");
            }

            if (SelectedBatchFilter is { IsAllBatches: false } batch)
            {
                parts.Add(batch.Display);
            }

            parts.Add(
                $"{FilterStartDate:yyyy-MM-dd} – {FilterEndDate:yyyy-MM-dd}"
            );

            return string.Join(" · ", parts);
        }
    }

    public bool CanClearSelection => HasSelection;

    public bool CanPrintReport => HasSelection;

    public bool CanReprintLabels => HasSelection;

    /// <summary>Raised when the operator asks to open Reprint Labels from the selection bar.</summary>
    public event EventHandler? ReprintLabelsRequested;

    /// <summary>
    /// Raised when the operator asks to select every row that matches the filter. The view shows the
    /// confirmation, because the count has to be stated before the rows are added.
    /// </summary>
    public event EventHandler? SelectAllMatchingRequested;

    /// <summary>True when rows exist that the explicit select-all-matching action would add.</summary>
    public bool HasSelectAllMatchingRows => SelectAllMatchingCount > 0;

    /// <summary>Asks the view to confirm how many rows the action would add.</summary>
    [RelayCommand]
    private void SelectAllMatchingRows()
    {
        if (HasSelectAllMatchingRows)
        {
            SelectAllMatchingRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Builds the batch report for the current batch.</summary>
    [RelayCommand(CanExecute = nameof(CanPrintReport))]
    private Task PrintReportAsync() => OnPrintReportRequestedAsync();

    /// <summary>Asks the shell to open Reprint Labels on the batch that was just saved.</summary>
    [RelayCommand(CanExecute = nameof(CanReprintLabels))]
    private void ReprintLabels() => ReprintLabelsRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Implemented by the batch report partial.</summary>
    private partial Task OnPrintReportRequestedAsync();

    /// <summary>
    /// Implemented by the batch handoff partial. Called once a save returns, so the handoff records
    /// what storage accepted rather than what was requested.
    /// </summary>
    partial void OnBatchSaveCompleted(int requestedRowCount, int persistedRowCount);

    /// <summary>
    /// True when every row on the visible page is ticked. Null when only some are, so the
    /// page checkbox shows an indeterminate state instead of lying.
    /// </summary>
    public bool? IsPageSelectionChecked
    {
        get
        {
            var page = Loads.ToList();

            if (page.Count == 0)
            {
                return false;
            }

            var ticked = page.Count(load => load.IsSelected);

            return ticked == 0 ? false : ticked == page.Count ? true : null;
        }
        set
        {
            if (value is not { } target)
            {
                return;
            }

            SetVisiblePageSelection(target);
        }
    }

    /// <summary>
    /// Ticks or clears every row on the visible page. Selecting every row that matches the filter is
    /// a separate action, so the page checkbox can never add a row the operator cannot see.
    /// </summary>
    public void SetVisiblePageSelection(bool selected)
    {
        foreach (var load in Loads)
        {
            if (!_deletedLoads.Contains(load))
            {
                load.IsSelected = selected;
            }
        }

        RecomputeSelectionSummary();
    }

    /// <summary>Adds or removes one row, which is what a ctrl-click means.</summary>
    public void ToggleRowSelection(Model_ReceivingLoad load)
    {
        ArgumentNullException.ThrowIfNull(load);

        if (_deletedLoads.Contains(load))
        {
            return;
        }

        load.IsSelected = !load.IsSelected;
        RecomputeSelectionSummary();
    }

    /// <summary>Explicitly sets one row's tick, which is what a shift-click run uses.</summary>
    public void SetRowSelected(Model_ReceivingLoad load, bool selected)
    {
        ArgumentNullException.ThrowIfNull(load);

        if (_deletedLoads.Contains(load))
        {
            return;
        }

        load.IsSelected = selected;
        RecomputeSelectionSummary();
    }

    /// <summary>
    /// Ticks a run of rows on the visible page, which is what a shift-click means.
    /// </summary>
    public void SelectPageRange(int fromIndex, int toIndex)
    {
        var page = Loads.ToList();
        var start = Math.Clamp(Math.Min(fromIndex, toIndex), 0, page.Count - 1);
        var end = Math.Clamp(Math.Max(fromIndex, toIndex), 0, page.Count - 1);

        for (var index = start; index <= end; index++)
        {
            if (!_deletedLoads.Contains(page[index]))
            {
                page[index].IsSelected = true;
            }
        }

        RecomputeSelectionSummary();
    }

    /// <summary>
    /// Ticks every row that matches the current filter, including rows on other pages. This is the
    /// only path that may add a row the operator cannot see, and the dialog states the count first.
    /// </summary>
    public void SelectAllMatching()
    {
        foreach (var load in _filteredLoads)
        {
            if (!_deletedLoads.Contains(load))
            {
                load.IsSelected = true;
            }
        }

        RecomputeSelectionSummary();
    }

    /// <summary>Drops every tick.</summary>
    [RelayCommand]
    public void ClearSelection()
    {
        foreach (var load in _allLoads)
        {
            if (load.IsSelected)
            {
                load.IsSelected = false;
            }
        }

        RecomputeSelectionSummary();
    }

    /// <summary>
    /// Clears any tick the current filter hides, so a skid is never changed while invisible.
    /// </summary>
    private void ClearSelectionOutside(IReadOnlyCollection<Model_ReceivingLoad> visible)
    {
        var visibleSet = visible.ToHashSet();

        foreach (var load in _allLoads)
        {
            if (load.IsSelected && !visibleSet.Contains(load))
            {
                load.IsSelected = false;
            }
        }
    }

    private void RecomputeSelectionSummary()
    {
        SelectionSummary = Helper_ReceivingBatchSelection.Build(_allLoads);
        NotifySelectionChanged();

        // Select-all-matching and Clear Selection tick rows the grid is not showing, so no row-level
        // property change reaches the reconciliation. Recomputing it here is what keeps the displayed
        // totals, and the acknowledgement given for them, true for the selection that now exists.
        RefreshReconciliation();
    }

    private void UpdateEditModeRemoveRowText() =>
        EditModeRemoveRowText = GetEditModeRemoveRowText(
            _editModeRemoveRowBaseText,
            SelectionSummary.Count
        );

    private static string GetEditModeRemoveRowText(string singularText, int selectedCount)
    {
        if (selectedCount <= 1 || string.IsNullOrWhiteSpace(singularText))
        {
            return singularText;
        }

        string trimmed = singularText.TrimEnd();
        if (trimmed.EndsWith("Row", StringComparison.OrdinalIgnoreCase) is false)
        {
            return singularText;
        }

        string plural = char.IsUpper(trimmed[^3]) ? "Rows" : "rows";
        return trimmed[..^3] + plural + singularText[trimmed.Length..];
    }

    private void NotifySelectionChanged()
    {
        UpdateEditModeRemoveRowText();
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(SelectionCountText));
        OnPropertyChanged(nameof(SelectionPartsText));
        OnPropertyChanged(nameof(SelectionLocationsText));
        OnPropertyChanged(nameof(SelectionPartsDetail));
        OnPropertyChanged(nameof(SelectionLocationsDetail));
        OnPropertyChanged(nameof(SelectAllMatchingCount));
        OnPropertyChanged(nameof(HasSelectAllMatchingRows));
        OnPropertyChanged(nameof(SelectAllMatchingDescription));
        OnPropertyChanged(nameof(CanClearSelection));
        OnPropertyChanged(nameof(CanPrintReport));
        OnPropertyChanged(nameof(CanReprintLabels));
        OnPropertyChanged(nameof(IsPageSelectionChecked));
        OnPropertyChanged(nameof(SelectAllMatchingDescription));

        ClearSelectionCommand.NotifyCanExecuteChanged();
        PrintReportCommand.NotifyCanExecuteChanged();
    }

    private static string DescribeDistinct(IReadOnlyList<string> values, string countText) =>
        values.Count switch
        {
            0 => string.Empty,
            1 => values[0],
            _ => countText,
        };

    /// <summary>
    /// Reads a settings default so a caption is never blank before the settings service answers.
    /// </summary>
    private static string DefaultText(string key) =>
        Settings.ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
            ? value
            : string.Empty;
}
