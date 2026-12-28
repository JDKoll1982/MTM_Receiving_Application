using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// The By Receiver list: the newest inventory receipts from Infor Visual, searched, paged, and
/// chosen to start the guided walk at Load Entry.
/// </summary>
/// <remarks>
/// The query reads one bounded window on entry and on refresh. Search and paging run over that
/// window in memory, so the pager always reflects the filtered count and typing never waits on the
/// source. The chosen row is written to <see cref="IService_ReceivingWorkflow"/> before the step
/// changes, because Load Entry reads the PO number and the part from it.
/// </remarks>
public partial class ViewModel_Receiving_ReceiverSelection
    : ViewModel_Receiving_StepBase,
        IResettableViewModel
{
    /// <summary>
    /// How many rows one read returns. The list is a working surface over recent receipts, so a
    /// bounded window is the requirement rather than a shortcut.
    /// </summary>
    /// <remarks>
    /// simplified: one 1000-row window is read and the search and page slice run over it in memory;
    /// move the search term and a page parameter into the query when the window stops covering the
    /// operator's history.
    /// </remarks>
    private const int RecentReceiverWindowSize = 1000;

    private const string DefaultFailureOperatorAction = "Could not load receivers. Select Retry.";

    private readonly IService_ReceivingWorkflow _workflowService;
    private readonly IService_InforVisual _inforVisualService;
    private readonly IService_Pagination _paginationService;
    private readonly IService_ReceivingSettings _receivingSettings;
    private readonly IService_SearchTokenService? _searchTokenService;
    private readonly IService_ReceivingPackageEstimate? _packageEstimateService;

    private char SearchTokenDelimiter =>
        _searchTokenService?.Delimiter ?? Helper_SearchTokens.DefaultDelimiter;

    private List<Model_InforVisualReceiverRow> _window = new();
    private bool _isLoading;
    private bool _hasLoaded;

    /// <summary>
    /// Bumped by every new read and by leaving the step, so a result that arrives after the operator
    /// moved on is discarded before it touches the list (FR-027).
    /// </summary>
    private int _readVersion;

    [ObservableProperty]
    public partial ObservableCollection<Model_InforVisualReceiverRow> Rows { get; set; } = new();

    [ObservableProperty]
    public partial Model_InforVisualReceiverRow? SelectedRow { get; set; }

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int PageSize { get; set; } = 50;

    [ObservableProperty]
    public partial bool IsFailed { get; set; }

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    [ObservableProperty]
    public partial bool IsChosen { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    // UI text, loaded from settings so every string on the screen has one owner.
    [ObservableProperty]
    public partial string SearchPlaceholderText { get; set; } = "Search all columns";

    [ObservableProperty]
    public partial string RowsPerPageText { get; set; } = "Rows per page";

    [ObservableProperty]
    public partial string RefreshText { get; set; } = "Refresh";

    [ObservableProperty]
    public partial string PreviousPageText { get; set; } = "Previous page";

    [ObservableProperty]
    public partial string NextPageText { get; set; } = "Next page";

    [ObservableProperty]
    public partial string PageIndicatorText { get; set; } = "Page {0} of {1}";

    [ObservableProperty]
    public partial string EmptyMessageText { get; set; } = "No receiver matched the search.";

    [ObservableProperty]
    public partial string FailureMessageText { get; set; } = "The recent receivers could not be loaded.";

    [ObservableProperty]
    public partial string RetryText { get; set; } = "Retry";

    [ObservableProperty]
    public partial string ColumnReceiverNumberText { get; set; } = "Receiver Number";

    [ObservableProperty]
    public partial string ColumnPoNumberText { get; set; } = "PO #";

    [ObservableProperty]
    public partial string ColumnLineNumberText { get; set; } = "Line #";

    [ObservableProperty]
    public partial string ColumnPartNumberText { get; set; } = "Part Number";

    [ObservableProperty]
    public partial string ColumnVendorText { get; set; } = "Vendor";

    [ObservableProperty]
    public partial string ColumnLocationReceivedToText { get; set; } = "Location Received to";

    [ObservableProperty]
    public partial string ColumnQtyReceivedText { get; set; } = "Qty Received";

    [ObservableProperty]
    public partial string ColumnQtyOrderedText { get; set; } = "Qty Ordered";

    [ObservableProperty]
    public partial string ColumnQtyRemainingText { get; set; } = "Qty Remaining on Line";

    [ObservableProperty]
    public partial string ColumnAvgPerPackageText { get; set; } = "Avg / Package";

    [ObservableProperty]
    public partial string ColumnEstRemainingText { get; set; } = "Est. Left";

    [ObservableProperty]
    public partial string SearchAccessibilityName { get; set; } = "Receiver search";

    [ObservableProperty]
    public partial string RowsPerPageAccessibilityName { get; set; } = "Rows per page";

    [ObservableProperty]
    public partial string ListAccessibilityName { get; set; } = "Recent receivers";

    /// <summary>
    /// Gets the row counts the page-size control offers, in the order it shows them.
    /// </summary>
    public ObservableCollection<int> PageSizes { get; } = [25, 50, 100, 200];

    /// <summary>Gets a value indicating whether a read is in flight.</summary>
    public bool IsLoading => _isLoading;

    /// <summary>Gets a value indicating whether the mode is open with rows on screen.</summary>
    public bool IsLoaded => _hasLoaded && !IsFailed && !IsEmpty && !IsChosen;

    /// <summary>Gets a value indicating whether the mode has not been opened yet.</summary>
    public bool IsIdle => !_hasLoaded && !_isLoading;

    /// <summary>Gets a value indicating whether the page holds at least one row.</summary>
    public bool HasRows => Rows.Count > 0;

    /// <summary>
    /// Gets the pager's page number. The controls stay present when everything fits on one page;
    /// they are simply inactive.
    /// </summary>
    public int CurrentPage => _paginationService.CurrentPage;

    /// <summary>Gets how many pages the filtered list spans.</summary>
    public int TotalPages => Math.Max(1, _paginationService.TotalPages);

    /// <summary>Gets how many rows the search matched.</summary>
    public int TotalItems => _paginationService.TotalItems;

    /// <summary>Gets a value indicating whether a previous page exists.</summary>
    public bool CanGoPreviousPage => _paginationService.HasPreviousPage;

    /// <summary>Gets a value indicating whether a next page exists.</summary>
    public bool CanGoNextPage => _paginationService.HasNextPage;

    /// <summary>
    /// Gets a value indicating whether any row may be chosen: the list has loaded on the receiver
    /// selection step, nothing is loading, and no failure or earlier choice has settled it (FR-027).
    /// </summary>
    public bool CanSelectRows =>
        _hasLoaded
        && !_isLoading
        && !IsFailed
        && !IsEmpty
        && !IsChosen
        && _workflowService.CurrentStep == Enum_ReceivingWorkflowStep.ReceiverSelection;

    /// <summary>
    /// True only when <paramref name="row"/> may be chosen right now: the list is settled on this
    /// step, no choice has been made, and the row is part of the latest result on screen (FR-027).
    /// </summary>
    /// <param name="row">The row the operator tried to pick.</param>
    public bool IsRowSelectable(Model_InforVisualReceiverRow? row)
    {
        if (row is null || !CanSelectRows)
        {
            return false;
        }

        return Rows.Contains(row) && _window.Contains(row);
    }

    /// <summary>Gets the page indicator, such as "Page 2 of 7".</summary>
    public string PageIndicator =>
        string.Format(
            string.IsNullOrWhiteSpace(PageIndicatorText) ? "Page {0} of {1}" : PageIndicatorText,
            CurrentPage,
            TotalPages
        );

    public ViewModel_Receiving_ReceiverSelection(
        IService_ReceivingWorkflow workflowService,
        IService_InforVisual inforVisualService,
        IService_Pagination paginationService,
        IService_ReceivingSettings receivingSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SearchTokenService? searchTokenService = null,
        IService_ReceivingPackageEstimate? packageEstimateService = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _workflowService =
            workflowService ?? throw new ArgumentNullException(nameof(workflowService));
        _inforVisualService =
            inforVisualService ?? throw new ArgumentNullException(nameof(inforVisualService));
        _paginationService =
            paginationService ?? throw new ArgumentNullException(nameof(paginationService));
        _receivingSettings =
            receivingSettings ?? throw new ArgumentNullException(nameof(receivingSettings));
        _searchTokenService = searchTokenService;
        _packageEstimateService = packageEstimateService;

        _paginationService.PageSize = PageSize;
        Activate();

        _ = LoadTextAsync();

        // The stored default can open the mode before this view model exists, in which case the
        // step-change event has already fired and only this first read reaches the source.
        if (_workflowService.CurrentStep == Enum_ReceivingWorkflowStep.ReceiverSelection)
        {
            _ = LoadAsync();
        }
    }

    private async Task LoadTextAsync()
    {
        try
        {
            SearchPlaceholderText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.SearchPlaceholder
            );
            RowsPerPageText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.RowsPerPage
            );
            RefreshText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.Refresh
            );
            PreviousPageText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.PreviousPage
            );
            NextPageText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.NextPage
            );
            PageIndicatorText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.PageIndicator
            );
            EmptyMessageText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.EmptyMessage
            );
            FailureMessageText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.FailureMessage
            );
            RetryText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.Retry
            );
            SearchAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.ReceiverSelectionSearch
            );
            RowsPerPageAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.ReceiverSelectionRowsPerPage
            );
            ListAccessibilityName = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.Accessibility.ReceiverSelectionList
            );

            ColumnReceiverNumberText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnReceiverNumber
            );
            ColumnPoNumberText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnPoNumber
            );
            ColumnLineNumberText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnLineNumber
            );
            ColumnPartNumberText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnPartNumber
            );
            ColumnVendorText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnVendor
            );
            ColumnLocationReceivedToText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnLocationReceivedTo
            );
            ColumnQtyReceivedText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnQtyReceived
            );
            ColumnQtyOrderedText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnQtyOrdered
            );
            ColumnQtyRemainingText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnQtyRemaining
            );
            var avgPerPackageText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnAvgPerPackage
            );
            var estRemainingText = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.ReceiverSelection.ColumnEstRemaining
            );

            if (!string.IsNullOrWhiteSpace(avgPerPackageText))
            {
                ColumnAvgPerPackageText = avgPerPackageText;
            }

            if (!string.IsNullOrWhiteSpace(estRemainingText))
            {
                ColumnEstRemainingText = estRemainingText;
            }

            var configuredPageSize = await _receivingSettings.GetIntAsync(
                ReceivingSettingsKeys.ReceiverSelection.DefaultPageSize
            );
            if (PageSizes.Contains(configuredPageSize))
            {
                PageSize = configuredPageSize;
            }

            NotifyPaginationChanged();
        }
        catch (Exception ex)
        {
            // The screen keeps the defaults already set on the properties above.
            _logger.LogError($"Error loading receiver list text from settings: {ex.Message}", ex);
        }
    }

    /// <summary>Listens for workflow step changes while the hosting page is loaded.</summary>
    public void Activate()
    {
        _workflowService.StepChanged -= OnStepChanged;
        _workflowService.StepChanged += OnStepChanged;
    }

    /// <summary>Stops listening when the hosting page unloads.</summary>
    public void Deactivate()
    {
        _workflowService.StepChanged -= OnStepChanged;
    }

    private void OnStepChanged(object? sender, EventArgs e)
    {
        if (_workflowService.CurrentStep != Enum_ReceivingWorkflowStep.ReceiverSelection)
        {
            // Leaving the step invalidates any read still in flight, so a late result can never
            // repopulate the list or offer a row for selection (FR-027).
            _readVersion++;
            OnPropertyChanged(nameof(CanSelectRows));
            return;
        }

        _ = LoadAsync();
    }

    /// <summary>
    /// Reads the source again. This is both the first read when the mode opens and the Refresh
    /// action, and it never leaves the mode.
    /// </summary>
    [RelayCommand]
    private async Task RefreshAsync() => await LoadAsync();

    /// <summary>Issues a second read after a failure.</summary>
    [RelayCommand]
    private async Task RetryAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        if (_isLoading)
        {
            return;
        }

        var version = ++_readVersion;
        _isLoading = true;
        OnPropertyChanged(nameof(IsLoading));
        OnPropertyChanged(nameof(IsIdle));
        OnPropertyChanged(nameof(CanSelectRows));
        IsFailed = false;
        IsChosen = false;
        ErrorMessage = string.Empty;

        try
        {
            var result = await _inforVisualService.GetRecentReceiversAsync(
                RecentReceiverWindowSize
            );

            if (version != _readVersion)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                _window = new List<Model_InforVisualReceiverRow>();
                await ReportFailureAsync(result.ErrorMessage, result.Exception);
                return;
            }

            await ApplyPackageEstimatesAsync(result.Data);

            if (version != _readVersion)
            {
                return;
            }

            _window = result.Data;
            _hasLoaded = true;
            ApplySource();
        }
        catch (Exception ex)
        {
            if (version != _readVersion)
            {
                return;
            }

            _logger.LogError($"Error loading recent receivers: {ex.Message}", ex);
            _window = new List<Model_InforVisualReceiverRow>();
            await ReportFailureAsync(ex.Message, ex);
        }
        finally
        {
            _isLoading = false;
            OnPropertyChanged(nameof(IsLoading));
            OnPropertyChanged(nameof(IsIdle));
            OnPropertyChanged(nameof(IsLoaded));
            OnPropertyChanged(nameof(CanSelectRows));
        }
    }

    private async Task ApplyPackageEstimatesAsync(List<Model_InforVisualReceiverRow> rows)
    {
        if (_packageEstimateService is null)
        {
            return;
        }

        try
        {
            var averages = await _packageEstimateService.GetAveragesByPartAsync();
            foreach (var row in rows)
            {
                var estimate = _packageEstimateService.BuildHistoryEstimate(
                    row.PartNumber,
                    row.QtyRemaining,
                    row.UnitOfMeasure,
                    averages
                );

                row.AverageQuantityPerPackage = estimate.HasAverage
                    ? estimate.AverageQuantityPerPackage
                    : 0m;
                row.EstimatedPackagesRemaining = estimate.HasAverage
                    ? estimate.EstimatedPackagesRemaining
                    : null;
                row.ExpectedPackageTypeName = estimate.PackageTypeName;
                row.AveragePerPackageDisplay = estimate.HasAverage
                    ? Helper_ReceivingPackageEstimate.FormatAverage(estimate)
                    : "-";
                row.EstimatedRemainingDisplay = estimate.HasAverage
                    ? Helper_ReceivingPackageEstimate.FormatExpectedCount(estimate)
                    : "-";
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Receiving package averages could not be applied to the receiver list: {ex.Message}"
            );
        }
    }

    /// <summary>
    /// Reports a failed read with the one safe operator message (FR-028): a short reference code and
    /// the recovery action, with the provider's own text sent to the restricted log under that code
    /// instead of the screen.
    /// </summary>
    private async Task ReportFailureAsync(string? detail, Exception? exception)
    {
        var incident = await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
            _errorHandler,
            BuildFailureOperatorAction(),
            exception,
            canRetry: true,
            detail
        );

        ErrorMessage = incident.OperatorMessage;
        IsFailed = true;
        IsEmpty = false;
        _hasLoaded = true;
        ApplySource();
        ShowStatus(ErrorMessage, InfoBarSeverity.Warning);
        OnPropertyChanged(nameof(IsLoaded));
        OnPropertyChanged(nameof(CanSelectRows));
    }

    /// <summary>
    /// The safe sentence the operator reads before the reference code. The configured failure text
    /// names the outcome; the recovery action is only added when it does not already name it.
    /// </summary>
    private string BuildFailureOperatorAction()
    {
        var configured = FailureMessageText?.Trim();

        if (string.IsNullOrEmpty(configured))
        {
            return DefaultFailureOperatorAction;
        }

        return configured.Contains("Retry", StringComparison.OrdinalIgnoreCase)
            ? configured
            : $"{configured} Select Retry.";
    }

    /// <summary>
    /// Re-applies the search to the read window and redisplays from the first page, then moves to
    /// the page that holds the row the walk was started from.
    /// </summary>
    private void ApplySource()
    {
        var filtered = ApplySearch(_window).ToList();
        _paginationService.SetSource(filtered);
        MoveToSelectedRowPage(filtered);
        RefreshPageRows();
    }

    /// <summary>
    /// Puts the page holding the row the walk was started from in front, so Back out of Load Entry
    /// lands on that row rather than on page one with nothing highlighted.
    /// </summary>
    private void MoveToSelectedRowPage(IReadOnlyList<Model_InforVisualReceiverRow> rows)
    {
        var key = _workflowService.SelectedReceiverKey;

        if (string.IsNullOrWhiteSpace(key) || _paginationService.PageSize <= 0)
        {
            return;
        }

        for (var index = 0; index < rows.Count; index++)
        {
            if (string.Equals(rows[index].SelectionKey, key, StringComparison.Ordinal))
            {
                _paginationService.GoToPage((index / _paginationService.PageSize) + 1);
                return;
            }
        }
    }

    private IEnumerable<Model_InforVisualReceiverRow> ApplySearch(
        IEnumerable<Model_InforVisualReceiverRow> rows
    )
    {
        var tokens = Helper_SearchTokens.Split(SearchText, SearchTokenDelimiter);

        if (tokens.Length == 0)
        {
            return rows;
        }

        return rows.Where(row => tokens.All(token => MatchesSearch(row, token)));
    }

    /// <summary>
    /// Matches the search text against every readable field on the receiver row, including the
    /// hidden received date, description, unit of measure and warehouse.
    /// </summary>
    private static bool MatchesSearch(Model_InforVisualReceiverRow row, string term)
    {
        return Contains(row.ReceiverNumber, term)
            || Contains(row.ReceivedDate.ToString("M/d/yyyy", CultureInfo.InvariantCulture), term)
            || Contains(row.ReceivedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), term)
            || Contains(row.PONumber, term)
            || Contains(row.POLineNumber, term)
            || Contains(row.PartNumber, term)
            || Contains(row.PartDescription, term)
            || Contains(row.UnitOfMeasure, term)
            || Contains(row.VendorName, term)
            || Contains(row.Warehouse, term)
            || Contains(row.LocationReceivedTo, term)
            || Contains(row.LocationReceivedToDisplay, term)
            || Contains(row.QtyReceivedDisplay, term)
            || Contains(row.QtyOrderedDisplay, term)
            || Contains(row.QtyRemainingDisplay, term)
            || Contains(row.AveragePerPackageDisplay, term)
            || Contains(row.EstimatedRemainingDisplay, term)
            || Contains(row.ExpectedPackageTypeName, term);
    }

    private static bool Contains(string? value, string term) =>
        !string.IsNullOrEmpty(value) && value.Contains(term, StringComparison.OrdinalIgnoreCase);

    private void RefreshPageRows()
    {
        Rows = new ObservableCollection<Model_InforVisualReceiverRow>(
            _paginationService.GetCurrentPageItems<Model_InforVisualReceiverRow>()
        );

        IsEmpty = _hasLoaded && !IsFailed && _paginationService.TotalItems == 0;
        RestoreHighlight();
        NotifyPaginationChanged();
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(IsLoaded));
        OnPropertyChanged(nameof(CanSelectRows));
    }

    /// <summary>
    /// Puts the row the walk was started from back on the highlight when the list is shown again.
    /// </summary>
    private void RestoreHighlight()
    {
        var key = _workflowService.SelectedReceiverKey;

        if (string.IsNullOrWhiteSpace(key))
        {
            SelectedRow = null;
            return;
        }

        SelectedRow =
            Rows.FirstOrDefault(row => string.Equals(row.SelectionKey, key, StringComparison.Ordinal))
            ?? _window.FirstOrDefault(row =>
                string.Equals(row.SelectionKey, key, StringComparison.Ordinal)
            );
    }

    partial void OnIsFailedChanged(bool value) => OnPropertyChanged(nameof(CanSelectRows));

    partial void OnIsChosenChanged(bool value) => OnPropertyChanged(nameof(CanSelectRows));

    partial void OnIsEmptyChanged(bool value) => OnPropertyChanged(nameof(CanSelectRows));

    private void NotifyPaginationChanged()
    {
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(TotalItems));
        OnPropertyChanged(nameof(CanGoPreviousPage));
        OnPropertyChanged(nameof(CanGoNextPage));
        OnPropertyChanged(nameof(PageIndicator));
    }

    partial void OnSearchTextChanged(string value)
    {
        if (!_hasLoaded || IsFailed)
        {
            return;
        }

        // The search runs on the already-filtered window, so it can never surface a receiver the
        // inventory or removal rules exclude.
        ApplySource();
    }

    partial void OnPageSizeChanged(int value)
    {
        if (value < 1)
        {
            return;
        }

        // The pagination service resets to the first page whenever the size changes.
        _paginationService.PageSize = value;
        RefreshPageRows();
    }

    /// <summary>
    /// Moves back one page of the filtered list.
    /// </summary>
    [RelayCommand]
    private void GoToPreviousPage()
    {
        if (_paginationService.PreviousPage())
        {
            RefreshPageRows();
        }
    }

    /// <summary>
    /// Moves forward one page of the filtered list.
    /// </summary>
    [RelayCommand]
    private void GoToNextPage()
    {
        if (_paginationService.NextPage())
        {
            RefreshPageRows();
        }
    }

    /// <summary>
    /// Carries the chosen row into the workflow state and moves on to Load Entry.
    /// </summary>
    /// <param name="row">The row the operator picked.</param>
    [RelayCommand]
    private void SelectRow(Model_InforVisualReceiverRow? row)
    {
        if (row is null)
        {
            return;
        }

        if (!IsRowSelectable(row))
        {
            _logger.LogWarning(
                "A receiver row that is not part of the current result on this step was not selectable."
            );
            return;
        }

        SelectedRow = row;

        // Load Entry reads the PO number and the part when it generates the loads, so both are
        // in place before the step changes.
        _workflowService.SelectedReceiver = row;
        _workflowService.CurrentPONumber = row.PONumber;
        _workflowService.CurrentPart = new Model_InforVisualPart
        {
            PartID = row.PartNumber,
            POLineNumber = row.POLineNumber,
            QtyOrdered = row.QtyOrdered,
            RemainingQuantity = (int)Math.Max(0m, Math.Round(row.QtyRemaining)),
            DefaultLocationId = row.LocationReceivedTo,
            Description = row.PartDescription,
            UnitOfMeasure = string.IsNullOrWhiteSpace(row.UnitOfMeasure)
                ? "EA"
                : row.UnitOfMeasure,
        };
        _workflowService.CurrentLocation = row.LocationReceivedTo;

        // The Heat/Lot page looks the vendor's custom variable column up by PO vendor name, so the
        // row's vendor has to be in place or that column disappears for a by-receiver walk.
        _workflowService.CurrentPOVendor = row.VendorName;

        IsChosen = true;
        OnPropertyChanged(nameof(IsLoaded));

        _workflowService.GoToStep(Enum_ReceivingWorkflowStep.LoadEntry);
    }

    /// <summary>
    /// Clears the list state for a new receipt. The next visit to the mode reads the source again.
    /// </summary>
    public void ResetToDefaults()
    {
        _hasLoaded = false;
        _readVersion++;
        _window = new List<Model_InforVisualReceiverRow>();
        _paginationService.SetSource(new List<Model_InforVisualReceiverRow>());
        SearchText = string.Empty;
        SelectedRow = null;
        IsFailed = false;
        IsEmpty = false;
        IsChosen = false;
        ErrorMessage = string.Empty;
        Rows = new ObservableCollection<Model_InforVisualReceiverRow>();
        NotifyPaginationChanged();
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(IsIdle));
        OnPropertyChanged(nameof(IsLoaded));
        OnPropertyChanged(nameof(CanSelectRows));
    }
}
