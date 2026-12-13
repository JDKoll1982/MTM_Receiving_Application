using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Reprint.Models;
using MTM_Receiving_Application.Module_Reprint.Settings;

namespace MTM_Receiving_Application.Module_Reprint.ViewModels;

/// <summary>
/// The two recency presets on the Reprint page and the two columns the receiving history carries.
/// </summary>
/// <remarks>
/// A recency preset widens the date range enough for the stored procedure to return the rows, then
/// keeps only the rows written inside the window, because FR-050 measures the time the history record
/// was written rather than the transaction date. Picking a date preset, a search or Clear batch
/// filter drops the window and returns the page to ordinary date search (FR-049).
/// </remarks>
public partial class ViewModel_Reprint_ModuleBase
{
    private TimeSpan? _recencyWindow;

    /// <summary>True while a recency preset is driving the grid.</summary>
    public bool IsRecencyFilterActive => _recencyWindow is not null;

    /// <summary>The 24-hour preset's caption, from settings.</summary>
    [ObservableProperty]
    public partial string Recent24HoursText { get; set; } = string.Empty;

    /// <summary>The 7-day preset's caption, from settings.</summary>
    [ObservableProperty]
    public partial string Recent7DaysText { get; set; } = string.Empty;

    /// <summary>
    /// True for a module whose history rows carry a location and a heat or lot. Dunnage and Volvo rows
    /// do not, so those pages are not given a column that would always be blank.
    /// </summary>
    protected virtual bool OffersLocationAndHeatColumns => false;

    /// <summary>
    /// Adds Location, visible by default because "which skid was in V-F0-07" is the question asked
    /// after the fact, and Heat/Lot, hidden by default and reachable from the column chooser.
    /// </summary>
    partial void OnColumnOptionsBuilt()
    {
        if (!OffersLocationAndHeatColumns)
        {
            return;
        }

        ColumnOptions.Add(
            new Model_ReprintColumnOption
            {
                Key = "Location",
                Header = TextOrDefault(ReprintSettingsKeys.UiText.ColumnLocation),
                IsVisible = true,
            }
        );
        ColumnOptions.Add(
            new Model_ReprintColumnOption
            {
                Key = "HeatLot",
                Header = TextOrDefault(ReprintSettingsKeys.UiText.ColumnHeatLot),
                IsVisible = false,
            }
        );

        OnPropertyChanged(nameof(LocationColumnHeader));
        OnPropertyChanged(nameof(HeatLotColumnHeader));
    }

    /// <summary>The grid header for the Location column, from settings.</summary>
    public string LocationColumnHeader => ColumnHeader("Location");

    /// <summary>The grid header for the Heat/Lot column, from settings.</summary>
    public string HeatLotColumnHeader => ColumnHeader("HeatLot");

    private string ColumnHeader(string key) =>
        ColumnOptions.FirstOrDefault(option => option.Key == key)?.Header ?? string.Empty;

    partial void OnUiTextBuilt()
    {
        Recent24HoursText = TextOrDefault(ReprintSettingsKeys.UiText.RecentlyModified24h);
        Recent7DaysText = TextOrDefault(ReprintSettingsKeys.UiText.RecentlyModified7d);
    }

    [RelayCommand]
    private Task LoadRecent24HoursAsync() => ApplyRecencyAsync(TimeSpan.FromHours(24), daysBack: 1);

    [RelayCommand]
    private Task LoadRecent7DaysAsync() => ApplyRecencyAsync(TimeSpan.FromDays(7), daysBack: 7);

    private async Task ApplyRecencyAsync(TimeSpan window, int daysBack)
    {
        _recencyWindow = window;

        // The stored procedure filters on the transaction date, so the range is widened to cover
        // every row the window can hold before the window itself is applied on the returned rows.
        _suppressFilterReload = true;
        StartDate = DateTime.Today.AddDays(-daysBack);
        EndDate = DateTime.Today;
        _suppressFilterReload = false;

        OnPropertyChanged(nameof(IsRecencyFilterActive));
        await ReloadAsync();
    }

    private void ClearRecencyWindow()
    {
        if (_recencyWindow is null)
        {
            return;
        }

        _recencyWindow = null;
        OnPropertyChanged(nameof(IsRecencyFilterActive));
    }
}
