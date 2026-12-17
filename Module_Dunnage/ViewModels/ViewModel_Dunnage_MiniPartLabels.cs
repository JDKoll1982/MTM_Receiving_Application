using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Helpers;

namespace MTM_Receiving_Application.Module_Dunnage.ViewModels;

/// <summary>
/// The Mini Part Labels window: the non-inventoried lines the signed-in operator can turn into
/// cut-apart miniature part labels, with a history switch, a search box and the sheet total.
/// </summary>
/// <remarks>
/// A line's quantity is the whole number of cut labels it prints, not the number of sheets. Cut labels are
/// packed four to a 6 x 4 sheet, so fifty labels print as twelve four-up sheets and one two-up sheet.
/// </remarks>
public partial class ViewModel_Dunnage_MiniPartLabels : ObservableObject
{
    private readonly IService_MySQL_Dunnage? _dunnageService;
    private readonly IService_LabelPrinting? _labelPrinting;
    private readonly IService_UserSessionManager? _sessionManager;
    private readonly IService_SearchTokenService? _searchTokenService;

    private readonly List<Model_DunnageMiniPartLabelRow> _allRows = [];
    private readonly SemaphoreSlim _reloadGate = new(1, 1);
    private readonly TaskCompletionSource _completion = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );

    private char SearchTokenDelimiter =>
        _searchTokenService?.Delimiter ?? Helper_SearchTokens.DefaultDelimiter;

    /// <summary>Creates the window's view model.</summary>
    /// <param name="dunnageService">Reads the active label queue and its archive.</param>
    /// <param name="labelPrinting">Prints the cut-apart mini label sheets.</param>
    /// <param name="sessionManager">Names the signed-in operator whose queue is shown.</param>
    /// <param name="searchTokenService">The user's multi-term search separator, when available.</param>
    public ViewModel_Dunnage_MiniPartLabels(
        IService_MySQL_Dunnage? dunnageService = null,
        IService_LabelPrinting? labelPrinting = null,
        IService_UserSessionManager? sessionManager = null,
        IService_SearchTokenService? searchTokenService = null
    )
    {
        _dunnageService = dunnageService;
        _labelPrinting = labelPrinting;
        _sessionManager = sessionManager;
        _searchTokenService = searchTokenService;
    }

    /// <summary>The rows the search box lets through.</summary>
    [ObservableProperty]
    public partial ObservableCollection<Model_DunnageMiniPartLabelRow> Rows { get; set; } = [];

    /// <summary>True when the list is reading the archive instead of the active queue.</summary>
    [ObservableProperty]
    public partial bool IsHistory { get; set; }

    /// <summary>The first archive day shown while the history switch is on.</summary>
    [ObservableProperty]
    public partial DateTimeOffset? HistoryFromDate { get; set; }

    /// <summary>The last archive day shown while the history switch is on.</summary>
    [ObservableProperty]
    public partial DateTimeOffset? HistoryToDate { get; set; }

    /// <summary>What the operator typed into the search box, narrowing the list as it is typed.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>The sentence under the list: what is being read, or what the last job did.</summary>
    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    /// <summary>True while the rows are being read or a job is being sent.</summary>
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>What the window is doing while it is busy, in the operator's words.</summary>
    [ObservableProperty]
    public partial string BusyText { get; set; } = string.Empty;

    /// <summary>The signed-in operator whose active queue is shown, or zero when nobody is signed in.</summary>
    public int OperatorEmployeeNumber { get; private set; }

    /// <summary>The window this window's preview is modal over.</summary>
    public IntPtr OwnerWindowHandle { get; set; }

    /// <summary>Completes when the operator closes the window.</summary>
    public Task Completion => _completion.Task;

    /// <summary>The window title.</summary>
    public string Title => "Mini Part Labels";

    /// <summary>The sentence that says what the window prints.</summary>
    public string Description =>
        "Cut-apart part labels for the non-inventoried workflow. Each 6 x 4 label holds four cut labels "
        + "(two across and two down) with dashed cut guides. A line's quantity is the number of cut "
        + "labels it makes, packed four to a sheet.";

    /// <summary>How many lines are listed after the search box narrows them.</summary>
    public string RowCountText =>
        Rows.Count == _allRows.Count
            ? $"{Rows.Count} line(s)"
            : $"{Rows.Count} of {_allRows.Count} line(s)";

    /// <summary>How many lines are ticked, as the toolbar pill words it.</summary>
    public int SelectedCount => _allRows.Count(row => row.IsSelected);

    /// <summary>How many lines are ticked, as the toolbar pill words it.</summary>
    public string SelectedText => $"{SelectedCount} selected";

    /// <summary>
    /// What the ticked lines print: the cut label count and the sheets they fill, naming any partial
    /// sheet, so the operator sees twelve full sheets plus one two-up sheet for fifty labels.
    /// </summary>
    public string SelectedSummaryText
    {
        get
        {
            var labels = _allRows.Where(row => row.IsSelected).Sum(row => row.CutLabels);

            if (labels == 0)
            {
                return "No lines ticked";
            }

            var sheets =
                (labels + Model_MiniPartLabelContent.CutLabelsPerSheet - 1)
                / Model_MiniPartLabelContent.CutLabelsPerSheet;
            var remainder = labels % Model_MiniPartLabelContent.CutLabelsPerSheet;

            return remainder == 0
                ? $"{labels} cut label(s) · {sheets} full sheet(s)"
                : $"{labels} cut label(s) · {sheets} sheet(s) ({sheets - 1} full + 1 with {remainder})";
        }
    }

    /// <summary>The history date range as the range button words it.</summary>
    public string HistoryRangeText =>
        (HistoryFromDate, HistoryToDate) switch
        {
            (null, null) => "Date range: last 7 days",
            ({ } from, null) => $"Dates: from {from:MM/dd/yyyy}",
            (null, { } to) => $"Dates: to {to:MM/dd/yyyy}",
            ({ } from, { } to) => $"Dates: {from:MM/dd/yyyy} – {to:MM/dd/yyyy}",
        };

    /// <summary>True when there is a row to show.</summary>
    public bool HasRows => Rows.Count > 0;

    /// <summary>True when the list has nothing to show, so the empty state takes its place.</summary>
    public bool HasNoRows => !HasRows && !IsBusy;

    /// <summary>The empty state's sentence, which names the source and the search.</summary>
    public string EmptyStateText =>
        !string.IsNullOrWhiteSpace(SearchText)
            ? "No lines match the search."
            : IsHistory
                ? "No archived lines fall in this date range."
                : "There are no queued non-inventoried lines for the signed-in operator.";

    /// <summary>True while there is a sentence under the list to read.</summary>
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    /// <summary>True when the ticked lines can be sent: at least one line is ticked and nothing is in flight.</summary>
    public bool CanPrint => !IsBusy && _labelPrinting is not null && SelectedCount > 0;

    partial void OnIsHistoryChanged(bool value) => _ = ReloadSourceAsync();

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilter();
        NotifySummaryChanged();
    }

    partial void OnHistoryFromDateChanged(DateTimeOffset? value) =>
        OnPropertyChanged(nameof(HistoryRangeText));

    partial void OnHistoryToDateChanged(DateTimeOffset? value) =>
        OnPropertyChanged(nameof(HistoryRangeText));

    partial void OnStatusMessageChanged(string value) =>
        OnPropertyChanged(nameof(HasStatusMessage));

    partial void OnIsBusyChanged(bool value) => NotifySummaryChanged();

    /// <summary>
    /// Prepares the window for one showing: the current operator's active queue, and the last seven days
    /// as the opening history range.
    /// </summary>
    /// <returns>A task that completes when the active queue has been read.</returns>
    public async Task InitializeAsync()
    {
        OperatorEmployeeNumber = _sessionManager?.CurrentSession?.User?.EmployeeNumber ?? 0;
        HistoryFromDate = new DateTimeOffset(DateTime.Today.AddDays(-7));
        HistoryToDate = new DateTimeOffset(DateTime.Today);

        await ReloadSourceAsync();
    }

    /// <summary>Reads the current source again, keeping the search box and every tick.</summary>
    /// <returns>A task that completes when the source has been read.</returns>
    [RelayCommand]
    public Task ReloadSourceAsync()
    {
        return ReloadSourceCoreAsync();
    }

    /// <summary>Reads the history rows for the chosen date range.</summary>
    /// <returns>A task that completes when the archive has been read.</returns>
    [RelayCommand]
    private Task ApplyHistoryRangeAsync() => ReloadSourceCoreAsync();

    /// <summary>Ticks every visible row.</summary>
    [RelayCommand]
    private void SelectAll()
    {
        foreach (var row in Rows)
        {
            row.IsSelected = true;
        }
    }

    /// <summary>Clears every visible row's tick.</summary>
    [RelayCommand]
    private void DeselectAll()
    {
        foreach (var row in Rows)
        {
            row.IsSelected = false;
        }
    }

    /// <summary>
    /// Sends the ticked lines to the print preview on the cut-apart miniature part label sheets.
    /// </summary>
    /// <returns>A task that completes when the job has been answered.</returns>
    [RelayCommand(CanExecute = nameof(CanPrint))]
    public async Task PrintAsync()
    {
        if (_labelPrinting is null)
        {
            StatusMessage = "The application label printer is not available.";
            return;
        }

        var lines = _allRows
            .Where(row => row.IsSelected && row.PartId.Length > 0 && row.CutLabels > 0)
            .Select(row => new Model_MiniPartLabelContent
            {
                PartId = row.PartId,
                Quantity = row.CutLabels,
            })
            .ToList();

        if (lines.Count == 0)
        {
            StatusMessage = "Tick at least one line with a part ID and quantity to print.";
            return;
        }

        IsBusy = true;
        BusyText = "Preparing the mini part label sheets…";

        try
        {
            var result = await _labelPrinting.PreviewMiniPartLabelSheetsAsync(
                lines,
                OwnerWindowHandle
            );

            StatusMessage = Helper_SharedPrintResultText.Describe(result);
        }
        catch (Exception exception)
        {
            StatusMessage = $"The mini part labels could not be printed: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
        }
    }

    /// <summary>Closes the window without printing anything further.</summary>
    [RelayCommand]
    private void Close() => _completion.TrySetResult();

    private async Task ReloadSourceCoreAsync()
    {
        await _reloadGate.WaitAsync();

        try
        {
            await LoadSourceAsync();
        }
        finally
        {
            _reloadGate.Release();
        }
    }

    private async Task LoadSourceAsync()
    {
        if (_dunnageService is null)
        {
            ReplaceRows((Model_DunnageLoad[])[]);
            StatusMessage = "The label queue is not available in this build.";
            return;
        }

        var history = IsHistory;

        IsBusy = true;
        BusyText = history ? "Reading archived lines…" : "Reading the active label queue…";

        try
        {
            Model_Dao_Result<List<Model_DunnageLoad>> result;

            if (history)
            {
                var (start, end) = NormalizeHistoryDateRange(
                    HistoryFromDate?.DateTime,
                    HistoryToDate?.DateTime
                );

                result = await _dunnageService.GetLoadsByDateRangeAsync(start, end);
            }
            else
            {
                result = await _dunnageService.GetActiveLabelDataAsync();
            }

            if (!result.IsSuccess)
            {
                ReplaceRows((Model_DunnageLoad[])[]);
                StatusMessage = $"The mini part label lines could not be read: {result.ErrorMessage}";
                return;
            }

            var loads = result.Data ?? new List<Model_DunnageLoad>();

            if (!history)
            {
                loads = loads
                    .Where(load => (load.EmployeeNumber ?? 0) == OperatorEmployeeNumber)
                    .ToList();
            }

            ReplaceRows(loads);

            StatusMessage = history
                ? $"{loads.Count} archived line(s) from {HistoryRangeSummary()}."
                : $"{loads.Count} queued line(s) for the signed-in operator.";
        }
        catch (Exception exception)
        {
            ReplaceRows((Model_DunnageLoad[])[]);
            StatusMessage = $"The mini part label lines could not be read: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifySummaryChanged();
        }
    }

    private void ReplaceRows(IReadOnlyList<Model_DunnageLoad> loads)
    {
        foreach (var row in _allRows)
        {
            row.PropertyChanged -= OnRowPropertyChanged;
        }

        _allRows.Clear();

        foreach (var load in loads)
        {
            var row = new Model_DunnageMiniPartLabelRow(load)
            {
                IsSelected = !IsHistory,
            };

            row.PropertyChanged += OnRowPropertyChanged;
            _allRows.Add(row);
        }

        ApplyFilter();
        NotifySummaryChanged();
    }

    private void ApplyFilter()
    {
        var tokens = Helper_SearchTokens.Split(SearchText, SearchTokenDelimiter);

        var visible = tokens.Length == 0
            ? _allRows.ToList()
            : _allRows.Where(row => tokens.All(token => MatchesSearch(row, token))).ToList();

        Rows = new ObservableCollection<Model_DunnageMiniPartLabelRow>(visible);
    }

    private static bool MatchesSearch(Model_DunnageMiniPartLabelRow row, string token) =>
        Contains(row.PartId, token)
        || Contains(row.TypeName, token)
        || Contains(row.QuantityText, token)
        || Contains(row.SheetsText, token)
        || Contains(row.ReceivedDateText, token)
        || Contains(row.Location, token)
        || Contains(row.PoNumber, token)
        || Contains(row.LabelNumber, token)
        || Contains(row.OperatorText, token);

    private static bool Contains(string? value, string token) =>
        !string.IsNullOrEmpty(token)
        && value is not null
        && value.Contains(token, StringComparison.OrdinalIgnoreCase);

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(Model_DunnageMiniPartLabelRow.IsSelected))
        {
            NotifySummaryChanged();
        }
    }

    private void NotifySummaryChanged()
    {
        OnPropertyChanged(nameof(RowCountText));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(SelectedText));
        OnPropertyChanged(nameof(SelectedSummaryText));
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(HasNoRows));
        OnPropertyChanged(nameof(EmptyStateText));
        OnPropertyChanged(nameof(CanPrint));
        PrintCommand.NotifyCanExecuteChanged();
    }

    private string HistoryRangeSummary()
    {
        var (start, end) = NormalizeHistoryDateRange(
            HistoryFromDate?.DateTime,
            HistoryToDate?.DateTime
        );

        return $"{start.ToString("M/d/yyyy", CultureInfo.InvariantCulture)} to {end.ToString("M/d/yyyy", CultureInfo.InvariantCulture)}";
    }

    private static (DateTime Start, DateTime End) NormalizeHistoryDateRange(
        DateTime? start,
        DateTime? end
    )
    {
        var normalizedStart = (start ?? DateTime.Today.AddDays(-7)).Date;
        var normalizedEnd = (end ?? DateTime.Today).Date.AddDays(1).AddTicks(-1);

        if (normalizedStart > normalizedEnd)
        {
            (normalizedStart, normalizedEnd) = (
                normalizedEnd.Date,
                normalizedStart.Date.AddDays(1).AddTicks(-1)
            );
        }

        return (normalizedStart, normalizedEnd);
    }
}
