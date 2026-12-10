using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Reprint.Models;
using MTM_Receiving_Application.Module_Reprint.Settings;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Module_Reprint.ViewModels;

/// <summary>
/// Shared behavior for the three Reprint Labels sub-pages (Receiving / Dunnage / Volvo):
/// date-range filters with presets, Search By + text, a checkbox history grid with red
/// already-queued rows, and a bottom footer (Select All / Reprint Selected / Back).
/// The per-module contract (history query + re-queue) is supplied by derived view models.
/// </summary>
public abstract partial class ViewModel_Reprint_ModuleBase : ViewModel_Shared_Base
{
    private readonly IService_SettingsCoreFacade _settingsCore;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_ReprintBatchHandoff _batchHandoff;
    private readonly IService_LabelViewLauncher _labelViewLauncher;
    private readonly IService_ReceivingLabelPathResolver _labelPathResolver;
    private Model_ReprintBatchHandoff? _batch;
    private bool _batchFallbackApplied;
    private bool _batchFallbackPending;
    private bool _isUpdatingSelectAll;
    private bool _suppressFilterReload;

    /// <summary>
    /// The load identifiers of the rows the last reprint queued, so a print from this page prints
    /// those tags and not every label another operator has waiting.
    /// </summary>
    private readonly HashSet<string> _queuedLoadIds = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Filled after the shared four columns are added, so a module that carries more columns appends
    /// them here instead of replacing the list.
    /// </summary>
    partial void OnColumnOptionsBuilt();

    /// <summary>Filled when the page activates, before the first load, so captions are ready.</summary>
    partial void OnUiTextBuilt();

    protected abstract string SearchBySettingsKey { get; }

    protected abstract string ModuleDisplayName { get; }

    protected abstract string ColumnOptionsSettingsKey { get; }

    protected abstract IReadOnlyList<Model_ReprintSearchByOption> BuildSearchByOptions();

    protected abstract Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> LoadHistoryAsync(
        Model_ReprintHistoryFilter filter
    );

    protected abstract Task<Model_Dao_Result<Model_ReprintBatchResult>> ExecuteReprintAsync(
        IReadOnlyList<string> historyIds
    );

    public event EventHandler? BackRequested;

    public event EventHandler<Model_ReprintBatchResult>? ReprintCompleted;

    [ObservableProperty]
    private DateTimeOffset? _startDate = DateTimeOffset.Now;

    [ObservableProperty]
    private DateTimeOffset? _endDate = DateTimeOffset.Now;

    [ObservableProperty]
    private bool _datePresetsExpanded;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private Model_ReprintSearchByOption? _selectedSearchBy;

    [ObservableProperty]
    private ObservableCollection<Model_ReprintSelectableRow> _historyRows = [];

    [ObservableProperty]
    private bool _hasRows;

    [ObservableProperty]
    private bool? _isSelectAllChecked;

    [ObservableProperty]
    private int _selectedCount;

    public ObservableCollection<Model_ReprintSearchByOption> SearchByOptions { get; } = [];

    public ObservableCollection<Model_ReprintColumnOption> ColumnOptions { get; } = [];

    public string DatePresetsToggleGlyph => DatePresetsExpanded ? "\uE76B" : "\uE76C";

    public bool CanReprint => SelectedCount > 0 && !IsBusy;

    public bool IsSelectAllEnabled => HistoryRows.Any(row => row.CanSelect);

    public bool HasAlreadyQueuedRows => HistoryRows.Any(row => row.AlreadyQueued && IsInBatch(row));

    public string SelectAllLabel => IsSelectAllChecked == true ? "Select None" : "Select All";

    public string ReprintButtonLabel =>
        IsBatchFilterActive
            ? PrintBatchLabel
            : SelectedCount > 0
                ? $"Reprint Selected ({SelectedCount})"
                : "Reprint Selected";

    protected ViewModel_Reprint_ModuleBase(
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SettingsCoreFacade settingsCore,
        IService_UserSessionManager sessionManager,
        IService_ReprintBatchHandoff batchHandoff,
        IService_LabelViewLauncher labelViewLauncher,
        IService_ReceivingLabelPathResolver labelPathResolver
    )
        : base(errorHandler, logger, notificationService)
    {
        _settingsCore = settingsCore;
        _sessionManager = sessionManager;
        _batchHandoff = batchHandoff;
        _labelViewLauncher = labelViewLauncher;
        _labelPathResolver = labelPathResolver;

        PrintControl = new ViewModel_Shared_PrintControl(
            PrintTypeCatalog.NormalLabelsKey,
            SelectedBatchScopeName,
            scopeCount: 0,
            printAction: PrintQueuedLabelsFromApplicationAsync,
            surfaceItems:
            [
                new Model_PrintControlItem(
                    "Print Mini Label",
                    PrintMiniLabelActionKey,
                    IsPrimaryAction: false,
                    OpensPage: Enum_PrintWindowPage.MiniLabels
                ),
                new Model_PrintControlItem(
                    "Open the label file in LABELVIEW",
                    OpenLabelFileActionKey,
                    IsPrimaryAction: false,
                    IsFallback: true
                ),
            ],
            surfaceAction: RunPrintControlSurfaceActionAsync
        );

        // A repeat re-sends the snapshot the label service kept, not the queue this page reads (FR-057).
        PrintControl.RepeatAction = RepeatQueuedLabelsAsync;
    }

    /// <summary>
    /// Repeats the queued job that went out last. The preview page overrides this with the snapshot the
    /// label service kept, so a repeat never re-reads the shared queue (FR-057, FR-058).
    /// </summary>
    /// <returns>The job's result.</returns>
    protected virtual Task<Model_PrintJobResult> RepeatQueuedLabelsAsync() =>
        Task.FromResult(Refused("There is no job to send again yet."));

    /// <summary>A refusal with the reason the operator reads.</summary>
    /// <param name="reason">Why nothing was sent.</param>
    /// <returns>The refused result.</returns>
    private static Model_PrintJobResult Refused(string reason) =>
        new()
        {
            JobId = Guid.NewGuid().ToString("N"),
            Outcome = Enum_PrintJobOutcome.Refused,
            Message = reason,
        };

    /// <summary>
    /// Called by the hosting page when it loads: builds the Search By options, restores the
    /// persisted Search By choice, and loads the initial (Today) history.
    /// </summary>
    public virtual async Task ActivateAsync()
    {
        foreach (var option in BuildSearchByOptions())
        {
            SearchByOptions.Add(option);
        }

        var persistedSearchBy = await GetPersistedSearchByAsync();
        SelectedSearchBy =
            SearchByOptions.FirstOrDefault(option => option.Key == persistedSearchBy)
            ?? SearchByOptions.FirstOrDefault();

        BuildColumnOptions();
        OnUiTextBuilt();
        await LoadColumnVisibilityAsync();

        _suppressFilterReload = true;
        StartDate = DateTime.Today;
        EndDate = DateTime.Today;
        _suppressFilterReload = false;

        ReadHandoff();
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task ReloadAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            DetachRowHandlers();
            var filter = new Model_ReprintHistoryFilter
            {
                StartDate = StartDate?.Date,
                EndDate = EndDate?.Date,
                SearchBy = SelectedSearchBy?.Key ?? "part",
                SearchText = SearchText,
            };

            var result = await LoadHistoryAsync(filter);
            if (!result.IsSuccess)
            {
                await _errorHandler.HandleErrorAsync(
                    result.ErrorMessage ?? $"Failed to load {ModuleDisplayName} history.",
                    Enum_ErrorSeverity.Warning
                );
                HistoryRows = [];
                HasRows = false;
                UpdateSelectionState();
                return;
            }

            var sourceRows = result.Data ?? [];
            if (_recencyWindow is { } window)
            {
                // FR-050: the presets cut on the time the history record was written, not on the
                // transaction date the stored procedure filters by.
                var cutoff = DateTime.Now.Subtract(window);
                sourceRows = sourceRows.Where(row => row.CreatedAt >= cutoff).ToList();
            }

            var rows = sourceRows.ConvertAll(row => new Model_ReprintSelectableRow(row));
            foreach (var row in rows)
            {
                row.PropertyChanged += Row_PropertyChanged;
            }

            // FR-047/FR-049: the batch filter narrows the grid to the batch's own rows, so the page
            // opens on the batch rather than on everything the date range happens to hold. It never
            // empties the grid: a batch with no history row yet falls back to the recency window.
            var batchRowCount = _batch is null ? 0 : rows.Count(IsInBatch);
            var displayedRows =
                batchRowCount > 0 ? rows.Where(IsInBatch).ToList() : rows;

            HistoryRows = new ObservableCollection<Model_ReprintSelectableRow>(displayedRows);
            HasRows = HistoryRows.Count > 0;
            ApplyColumnVisibilityToRows();
            ApplyBatchTicks();
            ApplyQueuedDetail();
            UpdateSelectionState();
        }
        finally
        {
            IsBusy = false;
        }

        // The batch had no row in the loaded window, so the range was widened to the last 24 hours.
        // Load it again, now that the busy flag is clear, instead of leaving the earlier rows on
        // screen under a notice that says otherwise.
        if (_batchFallbackPending)
        {
            _batchFallbackPending = false;
            await ReloadAsync();
        }
    }

    /// <summary>
    /// Reads the session handoff and tells the view that every batch-driven property changed, so the
    /// banner appears the moment the page activates rather than after the next interaction.
    /// </summary>
    private void ReadHandoff()
    {
        _batch = _batchHandoff.Current;
        NotifyBatchChanged();
    }

    /// <summary>Clears the date range so the full history is searched.</summary>
    [RelayCommand]
    private async Task LoadAllAsync()
    {
        ClearRecencyWindow();
        _suppressFilterReload = true;
        StartDate = null;
        EndDate = null;
        _suppressFilterReload = false;

        ReadHandoff();
        await ReloadAsync();
    }

    [RelayCommand]
    private Task LoadTodayAsync() => ApplyDateRangeAsync(DateTime.Today, DateTime.Today);

    [RelayCommand]
    private void ToggleDatePresets() => DatePresetsExpanded = !DatePresetsExpanded;

    [RelayCommand]
    private Task LoadYesterdayAsync() =>
        ApplyDateRangeAsync(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(-1));

    [RelayCommand]
    private Task LoadThisWeekAsync()
    {
        var start = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
        return ApplyDateRangeAsync(start, DateTime.Today);
    }

    [RelayCommand]
    private Task LoadThisMonthAsync()
    {
        var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        return ApplyDateRangeAsync(start, DateTime.Today);
    }

    [RelayCommand]
    private Task LoadThisQuarterAsync()
    {
        var quarterStartMonth = ((DateTime.Today.Month - 1) / 3) * 3 + 1;
        var start = new DateTime(DateTime.Today.Year, quarterStartMonth, 1);
        return ApplyDateRangeAsync(start, DateTime.Today);
    }

    [RelayCommand]
    private async Task ResetAsync()
    {
        ClearRecencyWindow();
        ForgetQueuedRows();
        _suppressFilterReload = true;
        StartDate = DateTime.Today;
        EndDate = DateTime.Today;
        SearchText = string.Empty;
        _suppressFilterReload = false;

        ReadHandoff();
        await ReloadAsync();
    }

    [RelayCommand]
    private void Back() => BackRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand(CanExecute = nameof(CanReprint))]
    private async Task ReprintAsync()
    {
        var selectedRows = HistoryRows.Where(row => row.IsSelected && row.CanSelect).ToList();
        var selectedIds = selectedRows.Select(row => row.HistoryId).ToList();

        if (selectedIds.Count == 0)
        {
            return;
        }

        IsBusy = true;
        QueueProgressText = FormatText(ReprintSettingsKeys.UiText.Queueing, selectedIds.Count);
        Model_ReprintBatchResult? completed = null;
        try
        {
            var result = await ExecuteReprintAsync(selectedIds);
            if (!result.IsSuccess || result.Data is null)
            {
                await _errorHandler.HandleErrorAsync(
                    result.ErrorMessage ?? "Reprint failed.",
                    Enum_ErrorSeverity.Warning
                );
                return;
            }

            completed = result.Data;
        }
        finally
        {
            IsBusy = false;
            QueueProgressText = string.Empty;
        }

        // The selected rows are in the queue now, so the page can print them without leaving.
        RememberQueuedRows(selectedRows);

        // Reload first: the summary offers a retry of the failed rows, so the grid has to reflect
        // what was queued before the operator can press it again.
        await ReloadAsync();

        QueueSummary = DescribeQueueResult(completed);
        LogBatchQueue(selectedIds.Count, completed);

        // FR-053: queueing and opening the label are one interaction.
        await OpenQueuedLabelAsync(completed);

        ReprintCompleted?.Invoke(this, completed);
    }

    private async Task ApplyDateRangeAsync(DateTime start, DateTime end)
    {
        ClearRecencyWindow();
        _suppressFilterReload = true;
        StartDate = start;
        EndDate = end;
        _suppressFilterReload = false;

        ReadHandoff();
        await ReloadAsync();
    }

    private void Row_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Model_ReprintSelectableRow.IsSelected))
        {
            UpdateSelectionState();
        }
    }

    private void DetachRowHandlers()
    {
        foreach (var row in HistoryRows)
        {
            row.PropertyChanged -= Row_PropertyChanged;
        }
    }

    private void UpdateSelectionState()
    {
        _isUpdatingSelectAll = true;
        try
        {
            var selectable = HistoryRows.Where(row => row.CanSelect).ToList();
            var selected = selectable.Count(row => row.IsSelected);

            if (selectable.Count == 0 || selected == 0)
            {
                IsSelectAllChecked = false;
            }
            else if (selected == selectable.Count)
            {
                IsSelectAllChecked = true;
            }
            else
            {
                IsSelectAllChecked = null;
            }

            SelectedCount = selected;
        }
        finally
        {
        OnPropertyChanged(nameof(SelectAllLabel));
        OnPropertyChanged(nameof(ReprintButtonLabel));
            _isUpdatingSelectAll = false;
        }

        OnPropertyChanged(nameof(CanReprint));
        OnPropertyChanged(nameof(IsSelectAllEnabled));
        OnPropertyChanged(nameof(HasAlreadyQueuedRows));
        ReprintCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsSelectAllCheckedChanged(bool? value)
    {
        if (_isUpdatingSelectAll)
        {
            return;
        }

        foreach (var row in HistoryRows.Where(row => row.CanSelect))
        {
            row.IsSelected = value == true;
        }

        UpdateSelectionState();
    }

    partial void OnDatePresetsExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(DatePresetsToggleGlyph));
    }

    partial void OnStartDateChanged(DateTimeOffset? value)
    {
        if (!_suppressFilterReload)
        {
            ClearRecencyWindow();
            _ = ReloadAsync();
        }
    }

    partial void OnEndDateChanged(DateTimeOffset? value)
    {
        if (!_suppressFilterReload)
        {
            ClearRecencyWindow();
            _ = ReloadAsync();
        }
    }

    partial void OnSelectedSearchByChanged(Model_ReprintSearchByOption? value)
    {
        if (value is null || SearchByOptions.Count == 0)
        {
            return;
        }

        _ = ReloadAsync();
        _ = PersistSearchByAsync();
    }

    public event EventHandler? ShowColumnChooserRequested;

    [RelayCommand]
    private void ShowColumnChooser() => ShowColumnChooserRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Fills the column chooser. A module that has more columns than the shared four appends them
    /// here, so a column never appears on a page whose rows cannot fill it.
    /// </summary>
    protected virtual void BuildColumnOptions()
    {
        ColumnOptions.Clear();
        ColumnOptions.Add(
            new Model_ReprintColumnOption { Key = "Date", Header = "Date", IsVisible = true }
        );
        ColumnOptions.Add(
            new Model_ReprintColumnOption { Key = "Part", Header = "Part", IsVisible = true }
        );
        ColumnOptions.Add(
            new Model_ReprintColumnOption { Key = "Qty", Header = "Qty", IsVisible = true }
        );
        ColumnOptions.Add(
            new Model_ReprintColumnOption
            {
                Key = "Reference",
                Header = "Reference",
                IsVisible = true,
            }
        );

        OnColumnOptionsBuilt();
    }

    private async Task LoadColumnVisibilityAsync()
    {
        var userId = _sessionManager.CurrentSession?.User?.EmployeeNumber;
        var result = await _settingsCore.GetSettingAsync(
            ReprintSettingsKeys.Category,
            ColumnOptionsSettingsKey,
            userId
        );

        if (!result.IsSuccess)
        {
            return;
        }

        var stored = result.Data?.Value ?? string.Empty;
        var visibleKeys = stored
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (visibleKeys.Count == 0)
        {
            return;
        }

        foreach (var option in ColumnOptions)
        {
            option.IsVisible = visibleKeys.Contains(option.Key);
        }
    }

    private async Task SaveColumnVisibilityAsync()
    {
        var userId = _sessionManager.CurrentSession?.User?.EmployeeNumber;
        var value = string.Join(
            ",",
            ColumnOptions.Where(option => option.IsVisible).Select(option => option.Key)
        );
        await _settingsCore.SetSettingAsync(
            ReprintSettingsKeys.Category,
            ColumnOptionsSettingsKey,
            value,
            userId
        );
    }

    /// <summary>Applies the current <see cref="ColumnOptions"/> to the grid rows.</summary>
    public void ApplyColumnVisibilityToRows()
    {
        bool IsVisible(string key, bool whenMissing = true) =>
            ColumnOptions.FirstOrDefault(option => option.Key == key)?.IsVisible ?? whenMissing;

        foreach (var row in HistoryRows)
        {
            row.ShowDateColumn = IsVisible("Date");
            row.ShowPartColumn = IsVisible("Part");
            row.ShowQtyColumn = IsVisible("Qty");
            row.ShowReferenceColumn = IsVisible("Reference");
            row.ShowLocationColumn = IsVisible("Location", whenMissing: false);
            row.ShowHeatLotColumn = IsVisible("HeatLot", whenMissing: false);
        }
    }

    /// <summary>
    /// Called after the column chooser is accepted: mirrors visibility to the grid rows and
    /// persists the choice per module.
    /// </summary>
    public async Task ApplyAndPersistColumnVisibilityAsync()
    {
        ApplyColumnVisibilityToRows();
        await SaveColumnVisibilityAsync();
    }

    private async Task<string> GetPersistedSearchByAsync()
    {
        var userId = _sessionManager.CurrentSession?.User?.EmployeeNumber;
        var result = await _settingsCore.GetSettingAsync(
            ReprintSettingsKeys.Category,
            SearchBySettingsKey,
            userId
        );
        return result.IsSuccess ? result.Data?.Value ?? string.Empty : string.Empty;
    }

    private async Task PersistSearchByAsync()
    {
        if (SelectedSearchBy is null)
        {
            return;
        }

        var userId = _sessionManager.CurrentSession?.User?.EmployeeNumber;
        await _settingsCore.SetSettingAsync(
            ReprintSettingsKeys.Category,
            SearchBySettingsKey,
            SelectedSearchBy.Key,
            userId
        );
    }

    // ------------------------------------------------------------------ batch handoff
    /// <summary>True when a saved batch is driving this page.</summary>
    public bool IsBatchFilterActive => _batch is not null;

    /// <summary>The saved batch, or null when the page is being used normally.</summary>
    public Model_ReprintBatchHandoff? Batch => _batch;

    public string BatchBannerTitle =>
        _batch is null ? string.Empty : FormatText(ReprintSettingsKeys.UiText.CurrentBatch, _batch.SkidCount);

    /// <summary>The batch id, so the banner names the batch it is showing.</summary>
    public string BatchBannerId =>
        _batch is null ? string.Empty : FormatText(ReprintSettingsKeys.UiText.BatchBannerId, _batch.BatchId);

    public string BatchBannerDetail =>
        _batch is null
            ? string.Empty
            : string.Format(
                CultureInfo.CurrentCulture,
                TextOrDefault(ReprintSettingsKeys.UiText.BatchBannerDetail),
                _batch.SourcePartId,
                _batch.TargetPartId,
                OperatorName(_batch),
                _batch.SkidCount
            );

    /// <summary>The operator's name, or the stored id when the session carried no name.</summary>
    private static string OperatorName(Model_ReprintBatchHandoff batch) =>
        string.IsNullOrWhiteSpace(batch.CreatedByDisplayName)
            ? batch.CreatedByUserId.ToString(CultureInfo.InvariantCulture)
            : batch.CreatedByDisplayName;

    public string BatchBannerReconciliation =>
        _batch?.ExpectedTotal is null
            ? string.Empty
            : string.Format(
                CultureInfo.CurrentCulture,
                TextOrDefault(ReprintSettingsKeys.UiText.BatchBannerReconciliation),
                _batch.SelectedTotal.ToString("N0", CultureInfo.CurrentCulture),
                _batch.ExpectedTotal.Value.ToString("N0", CultureInfo.CurrentCulture),
                _batch.Variance?.ToString("+0;-0;0", CultureInfo.CurrentCulture) ?? string.Empty
            );

    /// <summary>True when the batch does not balance, which raises the banner to a warning.</summary>
    public bool IsBatchOutOfBalance => _batch?.DoesNotBalance == true;

    /// <summary>The banner's severity: a warning while the batch does not balance.</summary>
    public Microsoft.UI.Xaml.Controls.InfoBarSeverity BatchBannerSeverity =>
        IsBatchOutOfBalance
            ? Microsoft.UI.Xaml.Controls.InfoBarSeverity.Warning
            : Microsoft.UI.Xaml.Controls.InfoBarSeverity.Informational;

    /// <summary>The clear-filter action's text, from settings.</summary>
    public string ClearBatchFilterText => TextOrDefault(ReprintSettingsKeys.UiText.ClearBatchFilter);

    /// <summary>The queue-anyway action's text, from settings.</summary>
    public string QueueAnywayText => TextOrDefault(ReprintSettingsKeys.UiText.QueueAnyway);

    /// <summary>The reprint confirmation's title, carrying the number of labels about to queue.</summary>
    public string ConfirmationTitleText =>
        FormatText(ReprintSettingsKeys.UiText.ConfirmationTitle, SelectedCount);

    /// <summary>The reprint confirmation's primary action, from settings.</summary>
    public string ConfirmationPrimaryText =>
        TextOrDefault(ReprintSettingsKeys.UiText.ConfirmationQueueLabels);

    /// <summary>The reprint confirmation's cancel action, from settings.</summary>
    public string ConfirmationCancelText =>
        TextOrDefault(ReprintSettingsKeys.UiText.ConfirmationCancel);

    /// <summary>The result summary's title, from settings.</summary>
    public string SummaryTitleText => TextOrDefault(ReprintSettingsKeys.UiText.SummaryTitle);

    /// <summary>The result summary's close action, from settings.</summary>
    public string SummaryCloseText => TextOrDefault(ReprintSettingsKeys.UiText.SummaryClose);

    /// <summary>The result summary's start-over action, from settings.</summary>
    public string SummaryStartOverText => TextOrDefault(ReprintSettingsKeys.UiText.SummaryStartOver);

    /// <summary>
    /// What the operator is about to queue: the count, and for a saved batch the transfer, the
    /// locations, the totals and the variance, with a plain note when it does not balance (FR-053).
    /// Every line comes from settings.
    /// </summary>
    public string BuildConfirmationContent()
    {
        var lines = new List<string>
        {
            FormatText(ReprintSettingsKeys.UiText.ConfirmationQueueCount, SelectedCount),
        };

        if (_batch is { } batch)
        {
            lines.Add(
                string.Format(
                    CultureInfo.CurrentCulture,
                    TextOrDefault(ReprintSettingsKeys.UiText.ConfirmationTransfer),
                    batch.SourcePartId,
                    batch.TargetPartId
                )
            );
            lines.Add(
                FormatText(
                    ReprintSettingsKeys.UiText.ConfirmationLocations,
                    string.Join(", ", batch.AffectedLocations)
                )
            );
            lines.Add(
                FormatText(
                    ReprintSettingsKeys.UiText.ConfirmationSelectedTotal,
                    batch.SelectedTotal.ToString("N0", CultureInfo.CurrentCulture)
                )
            );

            if (batch.ExpectedTotal is { } expected)
            {
                lines.Add(
                    FormatText(
                        ReprintSettingsKeys.UiText.ConfirmationExpectedTotal,
                        expected.ToString("N0", CultureInfo.CurrentCulture)
                    )
                );
                lines.Add(
                    FormatText(
                        ReprintSettingsKeys.UiText.ConfirmationVariance,
                        (batch.Variance ?? 0m).ToString("+0;-0;0", CultureInfo.CurrentCulture)
                    )
                );
            }

            if (batch.DoesNotBalance)
            {
                lines.Add(TextOrDefault(ReprintSettingsKeys.UiText.ConfirmationDoesNotBalance));
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// The three outcomes, reported separately and never as printed (FR-054), every line from settings.
    /// </summary>
    public string BuildSummaryContent(Model_ReprintBatchResult result) =>
        string.Join(
            Environment.NewLine,
            FormatText(ReprintSettingsKeys.UiText.SummaryDialogQueued, result.QueuedCount),
            FormatText(
                ReprintSettingsKeys.UiText.SummaryDialogAlreadyQueued,
                result.AlreadyQueuedCount
            ),
            FormatText(ReprintSettingsKeys.UiText.SummaryDialogFailed, result.FailedCount)
        );

    /// <summary>
    /// The summary's primary action: retry when anything failed, otherwise leave for the mode
    /// selection (FR-055).
    /// </summary>
    public string SummaryPrimaryText(Model_ReprintBatchResult result) =>
        result.FailedCount > 0
            ? TextOrDefault(ReprintSettingsKeys.UiText.RetryFailed)
            : TextOrDefault(ReprintSettingsKeys.UiText.SummaryModeSelection);

    [ObservableProperty]
    private string _batchNotice = string.Empty;

    /// <summary>The footer label, carrying the number of skids in the batch.</summary>
    public string PrintBatchLabel => FormatText(ReprintSettingsKeys.UiText.PrintBatch, _batch?.SkidCount ?? SelectedCount);

    /// <summary>
    /// True on a page whose module can print its queued labels from here. Receiving can, because it
    /// owns one label file per output and the label can also be drawn by the application itself.
    /// </summary>
    public virtual bool ShowsLabelPrintActions => false;

    /// <summary>
    /// True once a reprint has queued rows, which is when there is something to print.
    /// </summary>
    public bool CanPrintQueuedLabels => ShowsLabelPrintActions && _queuedLoadIds.Count > 0 && !IsBusy;

    /// <summary>What the print control prints on this page, in the operator's words.</summary>
    public const string SelectedBatchScopeName = Model_ReceivingQueueScopeCounts.SelectedBatchName;

    /// <summary>The one print control this page hosts: ordinary print, preview and the label files.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }

    /// <summary>
    /// What the queue holds under each name, so the panel can show the batch this page just queued
    /// beside the shared queue without ever adding them up (FR-067, FR-068).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SharedQueueScopeText))]
    [NotifyPropertyChangedFor(nameof(HasSharedQueueScope))]
    private Model_ReceivingQueueScopeCounts _queueScopeCounts =
        Model_ReceivingQueueScopeCounts.Empty;

    /// <summary>The shared queue, named and counted, for the queue panel.</summary>
    public string SharedQueueScopeText => QueueScopeCounts.SharedQueueText;

    /// <summary>True when anything is waiting in the shared queue, so the panel has a number to show.</summary>
    public bool HasSharedQueueScope => QueueScopeCounts.HasSharedQueue;

    /// <summary>
    /// Keeps the print control's scope, the caption and the panel's batch count in step, so the three
    /// can never name different numbers for the same batch.
    /// </summary>
    /// <param name="selectedBatch">How many rows the last reprint queued.</param>
    private void SetBatchScope(int selectedBatch)
    {
        PrintControl.UpdateScope(selectedBatch);
        QueueScopeCounts = QueueScopeCounts with { SelectedBatch = selectedBatch };
        OnPropertyChanged(nameof(PrintQueuedLabelsCaption));
        PrintLabelCommand.NotifyCanExecuteChanged();
        PrintMiniLabelCommand.NotifyCanExecuteChanged();
        PrintQueuedLabelsNativelyCommand.NotifyCanExecuteChanged();
    }

    private const string PrintMiniLabelActionKey = "reprint-mini-label";

    private const string OpenLabelFileActionKey = "reprint-label-file";

    /// <summary>
    /// The action's caption: what this page just queued, named as the selected batch with its count. No
    /// modifier key is mentioned because none is needed any more (FR-016, FR-067).
    /// </summary>
    public string PrintQueuedLabelsCaption =>
        _queuedLoadIds.Count == 1
            ? $"{SelectedBatchScopeName} (1 label)."
            : $"{SelectedBatchScopeName} ({_queuedLoadIds.Count} labels).";

    /// <summary>
    /// Opens the queued labels' label file in LabelView. A copy that is already open is brought to
    /// the front instead of starting a second one.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanPrintQueuedLabels))]
    private Task PrintLabelAsync() => OpenQueuedLabelFileAsync();

    /// <summary>Opens the mini label file for the same queued rows.</summary>
    [RelayCommand(CanExecute = nameof(CanPrintQueuedLabels))]
    private Task PrintMiniLabelAsync() => OpenQueuedMiniLabelFileAsync();

    /// <summary>
    /// Prints the queued labels from the application's own layout instead of opening LabelView, and
    /// reports the outcome on the page.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanPrintQueuedLabels))]
    private async Task PrintQueuedLabelsNativelyAsync()
    {
        var result = await PrintQueuedLabelsFromApplicationAsync();

        ShowStatus(
            Helper_SharedPrintResultText.Describe(result),
            result.Outcome == Enum_PrintJobOutcome.Sent
                ? InfoBarSeverity.Success
                : result.Outcome == Enum_PrintJobOutcome.Cancelled
                    ? InfoBarSeverity.Informational
                    : InfoBarSeverity.Warning
        );
    }

    /// <summary>
    /// Implemented by a module that can draw its own label. A module that cannot answers with a refusal
    /// rather than claiming a job it never sent.
    /// </summary>
    /// <returns>The job's result.</returns>
    protected virtual Task<Model_PrintJobResult> PrintQueuedLabelsFromApplicationAsync() =>
        Task.FromResult(
            new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Refused,
                Message = "This page cannot print its labels from the application yet.",
            }
        );

    /// <summary>Runs one of this page's own menu items, named by its action key.</summary>
    private async Task RunPrintControlSurfaceActionAsync(string actionKey)
    {
        switch (actionKey)
        {
            case PrintMiniLabelActionKey:
                await PrintMiniLabelAsync();
                break;

            case OpenLabelFileActionKey:
                await PrintLabelAsync();
                break;
        }
    }

    /// <summary>
    /// Set by the view's code-behind so a print action can parent its print preview to the app window
    /// without the ViewModel taking a dependency on UI types.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>The window handle to parent a print window to, or zero when the view has not set one.</summary>
    protected IntPtr OwnerWindowHandle => GetWindowHandle?.Invoke() ?? IntPtr.Zero;

    /// <summary>The load identifiers of the rows the last reprint queued.</summary>
    protected IReadOnlyCollection<string> QueuedLoadIds => _queuedLoadIds;

    /// <summary>The signed-in operator's employee number, or 0 when nobody is signed in.</summary>
    protected int SignedInEmployeeNumber =>
        _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;

    private Task OpenQueuedLabelFileAsync() => OpenLabelFileAsync(_labelPathResolver.ResolveAsync);

    private Task OpenQueuedMiniLabelFileAsync() =>
        OpenLabelFileAsync(_labelPathResolver.ResolveMiniAsync);

    /// <summary>
    /// Opens one of the module's label files, reporting the reason instead of failing silently.
    /// </summary>
    private async Task OpenLabelFileAsync(Func<Task<string>> resolveLabelPath)
    {
        try
        {
            var executablePath = await _labelViewLauncher.ResolveExecutablePathAsync();
            if (string.IsNullOrWhiteSpace(executablePath))
            {
                await _errorHandler.HandleErrorAsync(
                    TextOrDefault(ReprintSettingsKeys.UiText.LabelViewNotConfigured),
                    Enum_ErrorSeverity.Warning
                );
                return;
            }

            var labelPath = await resolveLabelPath();
            if (!_labelViewLauncher.IsLabelFilePathValid(labelPath))
            {
                await _errorHandler.HandleErrorAsync(
                    TextOrDefault(ReprintSettingsKeys.UiText.LabelFileNotConfigured),
                    Enum_ErrorSeverity.Warning
                );
                return;
            }

            var launch = await _labelViewLauncher.LaunchOrFocusLabelAsync(labelPath);

            if (!launch.IsSuccess)
            {
                await _errorHandler.HandleErrorAsync(
                    launch.ErrorMessage ?? TextOrDefault(ReprintSettingsKeys.UiText.LabelOpenFailed),
                    Enum_ErrorSeverity.Warning
                );
            }
        }
        catch (Exception exception)
        {
            _logger.LogError($"Opening the queued label failed: {exception.Message}");
        }
    }

    /// <summary>
    /// Keeps the print actions in step with the page's busy state, which the shared base raises.
    /// </summary>
    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.PropertyName == nameof(IsBusy))
        {
            NotifyPrintAvailabilityChanged();
        }
    }

    /// <summary>
    /// Records which rows the reprint queued, so the print actions know what to print and whether
    /// there is anything to print at all.
    /// </summary>
    private void RememberQueuedRows(IEnumerable<Model_ReprintSelectableRow> rows)
    {
        foreach (var row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.LoadId))
            {
                _queuedLoadIds.Add(row.LoadId);
            }
        }

        SetBatchScope(_queuedLoadIds.Count);
        NotifyPrintAvailabilityChanged();
    }

    private void NotifyPrintAvailabilityChanged()
    {
        OnPropertyChanged(nameof(CanPrintQueuedLabels));
        PrintLabelCommand.NotifyCanExecuteChanged();
        PrintMiniLabelCommand.NotifyCanExecuteChanged();
        PrintQueuedLabelsNativelyCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Drops the remembered queue, so a restarted page cannot print an earlier batch.</summary>
    private void ForgetQueuedRows()
    {
        if (_queuedLoadIds.Count == 0)
        {
            return;
        }

        _queuedLoadIds.Clear();
        SetBatchScope(0);
        NotifyPrintAvailabilityChanged();
    }

    /// <summary>The three outcomes, reported separately and never as printed.</summary>
    [ObservableProperty]
    private string _queueSummary = string.Empty;

    /// <summary>What is being queued while a queue runs, so the page reports progress (FR-056).</summary>
    [ObservableProperty]
    private string _queueProgressText = string.Empty;

    [RelayCommand]
    private async Task ClearBatchFilterAsync()
    {
        _batch = null;
        _batchFallbackApplied = false;
        BatchNotice = string.Empty;
        ClearRecencyWindow();
        NotifyBatchChanged();
        await ReloadAsync();
    }

    /// <summary>
    /// Queues the rows that were already queued, which is the one explicit way forward when every
    /// row in the batch already has a label.
    /// </summary>
    [RelayCommand]
    private async Task QueueAnywayAsync()
    {
        var alreadyQueuedRows = HistoryRows
            .Where(row => row.AlreadyQueued && IsInBatch(row))
            .ToList();
        var alreadyQueued = alreadyQueuedRows.Select(row => row.HistoryId).ToList();

        if (alreadyQueued.Count == 0)
        {
            return;
        }

        IsBusy = true;
        QueueProgressText = FormatText(ReprintSettingsKeys.UiText.Queueing, alreadyQueued.Count);
        Model_ReprintBatchResult? completed = null;
        try
        {
            var result = await ExecuteReprintAsync(alreadyQueued);
            if (result is { IsSuccess: true, Data: not null })
            {
                completed = result.Data;
            }
        }
        finally
        {
            IsBusy = false;
            QueueProgressText = string.Empty;
        }

        if (completed is null)
        {
            return;
        }

        RememberQueuedRows(alreadyQueuedRows);

        await ReloadAsync();

        QueueSummary = DescribeQueueResult(completed);
        LogBatchQueue(alreadyQueued.Count, completed);
        await OpenQueuedLabelAsync(completed);
        ReprintCompleted?.Invoke(this, completed);
    }

    private void LogBatchQueue(int requestedCount, Model_ReprintBatchResult result)
    {
        if (_batch is not null)
        {
            _logger.LogInfo(
                $"Batch {_batch.BatchId}: requested {requestedCount}, queued {result.QueuedCount}, "
                    + $"already queued {result.AlreadyQueuedCount}, failed {result.FailedCount}"
            );
        }
    }

    /// <summary>
    /// True when this row belongs to the batch driving the page, or when no batch is driving it and
    /// the whole visible page is in scope. A saved batch is recognised by either identifier it
    /// carries: the history row id when one was known, and the load id the save always knows.
    /// </summary>
    private bool IsInBatch(Model_ReprintSelectableRow row)
    {
        if (_batch is null)
        {
            return true;
        }

        return _batch.AffectedHistoryIds.Contains(row.HistoryId, StringComparer.Ordinal)
            || (
                _batch.AffectedLoadIds.Count > 0
                && row.LoadId.Length > 0
                && _batch.AffectedLoadIds.Contains(row.LoadId, StringComparer.OrdinalIgnoreCase)
            );
    }

    private void ApplyBatchTicks()
    {
        if (_batch is null)
        {
            return;
        }

        var inBatch = HistoryRows.Where(IsInBatch).ToList();

        foreach (var row in inBatch.Where(row => row.CanSelect))
        {
            row.IsSelected = true;
        }

        if (inBatch.Count == 0)
        {
            BatchNotice = TextOrDefault(ReprintSettingsKeys.UiText.NoHistoryRowYet);
            FallBackToRecencyOnce();
        }
    }

    private void FallBackToRecencyOnce()
    {
        if (_batchFallbackApplied)
        {
            return;
        }

        _batchFallbackApplied = true;
        _suppressFilterReload = true;
        StartDate = DateTime.Today.AddDays(-1);
        EndDate = DateTime.Today;
        _suppressFilterReload = false;
        _batchFallbackPending = true;
    }

    /// <summary>
    /// Names who queued an already-queued row and when, and says whether the queue record was written
    /// by the batch driving the page or by an earlier run (FR-052). A row that is not queued says
    /// nothing.
    /// </summary>
    private void ApplyQueuedDetail()
    {
        foreach (var row in HistoryRows)
        {
            // The queue record belongs to this batch only when it was written at or after the save
            // that published the batch; anything older was queued by an earlier run.
            row.IsQueuedByCurrentBatch =
                row.AlreadyQueued
                && _batch is not null
                && IsInBatch(row)
                && row.QueuedAt is { } queuedAt
                && queuedAt >= _batch.CreatedUtc.ToLocalTime();

            // A queue row with neither an owner nor a time says nothing rather than inventing one.
            if (
                !row.AlreadyQueued
                || (string.IsNullOrWhiteSpace(row.QueuedBy) && row.QueuedAt is null)
            )
            {
                row.QueuedDetailText = string.Empty;
                row.IsQueuedByCurrentBatch = false;
                continue;
            }

            var who = string.IsNullOrWhiteSpace(row.QueuedBy)
                ? TextOrDefault(ReprintSettingsKeys.UiText.QueuedUnknown)
                : row.QueuedBy;
            var when = row.QueuedAt is { } writtenAt
                ? writtenAt.ToString("g", CultureInfo.CurrentCulture)
                : TextOrDefault(ReprintSettingsKeys.UiText.QueuedUnknown);
            var key =
                _batch is null
                    ? ReprintSettingsKeys.UiText.QueuedDetail
                    : row.IsQueuedByCurrentBatch
                        ? ReprintSettingsKeys.UiText.QueuedDetailInThisBatch
                        : ReprintSettingsKeys.UiText.QueuedDetailInEarlierRun;

            row.QueuedDetailText = string.Format(
                CultureInfo.CurrentCulture,
                TextOrDefault(key),
                who,
                when
            );
        }
    }

    private string DescribeQueueResult(Model_ReprintBatchResult result) =>
        string.Join(
            " · ",
            FormatText(ReprintSettingsKeys.UiText.SummaryQueued, result.QueuedCount),
            FormatText(ReprintSettingsKeys.UiText.SummaryAlreadyQueued, result.AlreadyQueuedCount),
            FormatText(ReprintSettingsKeys.UiText.SummaryFailed, result.FailedCount)
        );

    /// <summary>
    /// Opens the queued labels' own label file in LabelView, the step that turns "queued" into a label
    /// on the operator's screen (FR-053). A queue that queued nothing opens nothing, and a missing
    /// configuration is reported without undoing the queue.
    /// </summary>
    private async Task OpenQueuedLabelAsync(Model_ReprintBatchResult result)
    {
        if (result.QueuedCount == 0)
        {
            return;
        }

        try
        {
            var executablePath = await _labelViewLauncher.ResolveExecutablePathAsync();
            if (string.IsNullOrWhiteSpace(executablePath))
            {
                await _errorHandler.HandleErrorAsync(
                    TextOrDefault(ReprintSettingsKeys.UiText.LabelViewNotConfigured),
                    Enum_ErrorSeverity.Warning
                );
                return;
            }

            var labelPath = await _labelPathResolver.ResolveAsync();
            if (!_labelViewLauncher.IsLabelFilePathValid(labelPath))
            {
                await _errorHandler.HandleErrorAsync(
                    TextOrDefault(ReprintSettingsKeys.UiText.LabelFileNotConfigured),
                    Enum_ErrorSeverity.Warning
                );
                return;
            }

            var launch = await _labelViewLauncher.LaunchOrFocusLabelAsync(labelPath);
            if (!launch.IsSuccess)
            {
                await _errorHandler.HandleErrorAsync(
                    launch.ErrorMessage ?? TextOrDefault(ReprintSettingsKeys.UiText.LabelOpenFailed),
                    Enum_ErrorSeverity.Warning
                );
            }
        }
        catch (Exception exception)
        {
            _logger.LogError($"Opening the queued label failed: {exception.Message}");
        }
    }

    private void NotifyBatchChanged()
    {
        OnPropertyChanged(nameof(IsBatchFilterActive));
        OnPropertyChanged(nameof(Batch));
        OnPropertyChanged(nameof(BatchBannerTitle));
        OnPropertyChanged(nameof(BatchBannerId));
        OnPropertyChanged(nameof(BatchBannerDetail));
        OnPropertyChanged(nameof(BatchBannerReconciliation));
        OnPropertyChanged(nameof(IsBatchOutOfBalance));
        OnPropertyChanged(nameof(BatchBannerSeverity));
        OnPropertyChanged(nameof(PrintBatchLabel));
    }

    private static string FormatText(string key, object value) =>
        string.Format(CultureInfo.CurrentCulture, TextOrDefault(key), value);

    private static string TextOrDefault(string key) =>
        ReprintSettingsKeys.StringDefaults.TryGetValue(key, out var value) ? value : string.Empty;
}
