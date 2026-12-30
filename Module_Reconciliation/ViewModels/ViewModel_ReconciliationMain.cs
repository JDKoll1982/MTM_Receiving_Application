using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Reconciliation.Contracts;
using MTM_Receiving_Application.Module_Reconciliation.Models;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Windows.ApplicationModel.DataTransfer;

namespace MTM_Receiving_Application.Module_Reconciliation.ViewModels;

/// <summary>
/// The working page. It depends only on the module's three published services,
/// never on a data access class and never on a collaborator (R-MVVM-01, R-MVVM-09).
/// It works one calendar day at a time and opens on today (FR-007, FR-008).
/// </summary>
public partial class ViewModel_ReconciliationMain : ViewModel_Shared_Base
{
    private readonly IService_ReconciliationPreview _preview;
    private readonly IService_ReconciliationDayReader _dayReader;
    private readonly IService_SearchTokenService? _searchTokenService;
    private Model_ReconciliationDay? _shownDay;

    protected char SearchTokenDelimiter =>
        _searchTokenService?.Delimiter ?? Helper_SearchTokens.DefaultDelimiter;

    /// <summary>Creates the working page view model.</summary>
    public ViewModel_ReconciliationMain(
        IService_ReconciliationPreview preview,
        IService_ReconciliationDayReader dayReader,
        IService_ReconciliationWriteService writeService,
        IService_ReconciliationSettings settings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SearchTokenService? searchTokenService = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _preview = preview;
        _dayReader = dayReader;
        _searchTokenService = searchTokenService;
        WriteService = writeService;
        ReconciliationSettings = settings;

        SelectedDate = DateOnly.FromDateTime(DateTime.Today);
        SweepStartDate = SelectedDate;
        SweepEndDate = SelectedDate;
    }

    /// <summary>The write service the review cycle submits every accepted line through.</summary>
    protected IService_ReconciliationWriteService WriteService { get; }

    /// <summary>The module's two windows, read once by a sweep and never written here.</summary>
    protected IService_ReconciliationSettings ReconciliationSettings { get; }

    /// <summary>The finding currently selected in the grid.</summary>
    [ObservableProperty]
    public partial Model_ReconciliationFinding? SelectedFinding { get; set; }

    /// <summary>The working day.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedDateOffset))]
    [NotifyPropertyChangedFor(nameof(DayHeaderText))]
    public partial DateOnly SelectedDate { get; set; }

    /// <summary>Filters the grid to a part or purchase order fragment.</summary>
    [ObservableProperty]
    public partial string TextFilter { get; set; } = string.Empty;

    /// <summary>Filters the grid to one outcome, or null for every outcome.</summary>
    [ObservableProperty]
    public partial Enum_ReconciliationOutcome? OutcomeFilter { get; set; }

    /// <summary>The day's counts.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryLineText))]
    [NotifyPropertyChangedFor(nameof(ResidualDisagreementText))]
    [NotifyPropertyChangedFor(nameof(HasResidualDisagreement))]
    public partial Model_ReconciliationDaySummary Summary { get; set; } = new();

    /// <summary>The day's lifecycle state.</summary>
    [ObservableProperty]
    public partial Enum_ReconciliationDayState DayState { get; set; } = Enum_ReconciliationDayState.NotLoaded;

    /// <summary>A page-level reason for an empty day, or an empty string.</summary>
    [ObservableProperty]
    public partial string EmptyStateMessage { get; set; } = string.Empty;

    /// <summary>A page-level failure reason, or an empty string.</summary>
    [ObservableProperty]
    public partial string FailureMessage { get; set; } = string.Empty;

    /// <summary>True while the inline Infor Visual retry banner is shown.</summary>
    [ObservableProperty]
    public partial bool IsVisualUnavailable { get; set; }

    /// <summary>
    /// The run identifier the summary strip shows and the copy action writes to the
    /// clipboard. FR-049 requires it on the page, not only in the log.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRunIdentifier))]
    public partial string RunIdentifier { get; set; } = string.Empty;

    /// <summary>The Infor Visual user attribution the summary strip shows.</summary>
    [ObservableProperty]
    public partial string VisualUserText { get; set; } = string.Empty;

    /// <summary>The run duration, formatted for display.</summary>
    [ObservableProperty]
    public partial string RunDurationText { get; set; } = string.Empty;

    /// <summary>The position of the selected line in the review cycle.</summary>
    [ObservableProperty]
    public partial int CurrentLineIndex { get; set; }

    /// <summary>The number of lines the review cycle covers.</summary>
    [ObservableProperty]
    public partial int TotalLineCount { get; set; }

    /// <summary>Accepted lines for this session.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CyclePositionText))]
    [NotifyPropertyChangedFor(nameof(RunProvenanceText))]
    public partial int AcceptedCount { get; set; }

    /// <summary>Skipped lines for this session.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CyclePositionText))]
    [NotifyPropertyChangedFor(nameof(RunProvenanceText))]
    public partial int SkippedCount { get; set; }

    /// <summary>Every finding the loaded day produced.</summary>
    public ObservableCollection<Model_ReconciliationFinding> Findings { get; } = [];

    /// <summary>The findings that pass the current filters, which is what the grid shows.</summary>
    public ObservableCollection<Model_ReconciliationFinding> VisibleFindings { get; } = [];

    /// <summary>The outcome filter's choices, the line that clears the filter first.</summary>
    public IReadOnlyList<Model_ReconciliationOutcomeFilterChoice> OutcomeFilterChoices =>
        Model_ReconciliationOutcomeFilterChoice.All;

    /// <summary>The outcome filter as the selector shows it.</summary>
    public Model_ReconciliationOutcomeFilterChoice? OutcomeFilterChoice
    {
        get => OutcomeFilterChoices.FirstOrDefault(choice => choice.Outcome == OutcomeFilter);
        set => OutcomeFilter = value?.Outcome;
    }

    /// <summary>The visible findings grouped by part and received date, which is the grid's source.</summary>
    public ObservableCollection<Model_ReconciliationFindingGroup> GroupedFindings { get; } = [];

    /// <summary>
    /// The grid's rows as one flat list: each group's header followed by that group's
    /// lines, unless the group is folded shut. A grouped source cannot be collapsed,
    /// so the header and its rows are listed together and the fold is expressed by
    /// leaving the lines out.
    /// </summary>
    public ObservableCollection<object> GridRows { get; } = [];

    /// <summary>The group keys the operator has folded shut.</summary>
    private readonly HashSet<string> _collapsedGroupKeys = new(StringComparer.Ordinal);

    /// <summary>
    /// Folds one group open or shut and relists the grid. The group keeps its own
    /// lines either way, so its row count stays readable while it is closed.
    /// </summary>
    /// <param name="groupKey">The part-and-date key of the group to toggle.</param>
    [RelayCommand]
    private void ToggleGroup(string? groupKey)
    {
        if (string.IsNullOrWhiteSpace(groupKey))
        {
            return;
        }

        if (_collapsedGroupKeys.Add(groupKey) is false)
        {
            _collapsedGroupKeys.Remove(groupKey);
        }

        RebuildGroups();
    }

    /// <summary>
    /// The grid's selected row, which is either a line or a group header. Selecting a
    /// header only folds nothing in: the selection is put back on the line it was on,
    /// because a header is not something the detail pane can show.
    /// </summary>
    public object? SelectedGridRow
    {
        get => SelectedFinding;
        set
        {
            if (value is Model_ReconciliationFinding finding)
            {
                SelectedFinding = finding;
                return;
            }

            if (value is null)
            {
                SelectedFinding = null;
                return;
            }

            OnPropertyChanged(nameof(SelectedGridRow));
        }
    }

    /// <summary>
    /// The working day as the date picker understands it. The offset must be the
    /// machine's local offset: a UTC offset moves a midnight date into the previous
    /// day west of Greenwich, so the picker would show the wrong day and every change
    /// would push it back another one.
    /// </summary>
    public DateTimeOffset SelectedDateOffset =>
        new(SelectedDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local));

    /// <summary>The working day as the summary strip shows it.</summary>
    public string DayHeaderText =>
        SelectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>
    /// The lines the review cycle covers: writable lines only. A line that cannot be
    /// pre-filled never enters the cycle and is reached through Needs Attention instead
    /// (FR-046).
    /// </summary>
    protected IReadOnlyList<Model_ReconciliationFinding> GetReviewableFindings() =>
        Findings
            .Where(finding => finding.State is Enum_ReconciliationFindingState.Writable)
            .ToList();

    /// <summary>Loads the day the page is already positioned on.</summary>
    public Task LoadSelectedDateAsync() => LoadDayAsync(SelectedDate);

    /// <summary>Loads a day the operator picked.</summary>
    /// <param name="date">The day to load.</param>
    public Task SelectDateAsync(DateOnly date) => LoadDayAsync(date);

    /// <summary>Moves to the nearest earlier day that holds receiving rows.</summary>
    [RelayCommand]
    private async Task GoToPreviousDayAsync()
    {
        DateOnly? nearest = await FindNearestDayAsync(-1);

        if (nearest.HasValue is false)
        {
            ShowStatus("There is no earlier receiving day.", InfoBarSeverity.Informational);
            return;
        }

        await LoadDayAsync(nearest.Value);
    }

    /// <summary>Moves to the nearest later day that holds receiving rows.</summary>
    [RelayCommand]
    private async Task GoToNextDayAsync()
    {
        DateOnly? nearest = await FindNearestDayAsync(1);

        if (nearest.HasValue is false)
        {
            ShowStatus("There is no later receiving day.", InfoBarSeverity.Informational);
            return;
        }

        await LoadDayAsync(nearest.Value);
    }

    /// <summary>Returns to today in one action, from any position.</summary>
    [RelayCommand]
    private Task GoToTodayAsync() =>
        LoadDayAsync(DateOnly.FromDateTime(DateTime.Today));

    private async Task<DateOnly?> FindNearestDayAsync(int direction)
    {
        var result = await _dayReader.FindNearestActiveDayAsync(SelectedDate, direction);

        if (result.IsSuccess is false)
        {
            ShowStatus(result.ErrorMessage, InfoBarSeverity.Error);
            return null;
        }

        return result.Data;
    }

    private async Task LoadDayAsync(DateOnly date)
    {
        IsBusy = true;
        SelectedDate = date;
        FailureMessage = string.Empty;
        IsVisualUnavailable = false;

        try
        {
            var result = await _preview.PreviewDayAsync(date);

            if (result.IsSuccess is false || result.Data is null)
            {
                DayState = Enum_ReconciliationDayState.Failed;
                FailureMessage = result.ErrorMessage;
                ClearPage();
                return;
            }

            ApplyDay(result.Data);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Drops every value the page derived from the day that was showing, so a failed
    /// load cannot leave the earlier day's rows, selection or counts on screen under
    /// the new day's header (FR-048, FR-046). The day state and the failure reason are
    /// the caller's, because they describe the day that failed rather than the old one.
    /// The grid is emptied through <see cref="ApplyFilters"/>, the same path a loaded
    /// day uses, so the grouped source and the flat source cannot drift apart.
    /// </summary>
    private void ClearPage()
    {
        Findings.Clear();
        ApplyFilters();
        _shownDay = null;
        Summary = new Model_ReconciliationDaySummary();
        SelectedFinding = null;
        DestinationField = string.Empty;
        EmptyStateMessage = string.Empty;
        CurrentLineIndex = 0;
        TotalLineCount = 0;
        UpdateUnresolvedCount();
        RunIdentifier = string.Empty;
        VisualUserText = string.Empty;
        RunDurationText = string.Empty;
    }

    /// <summary>Replaces the page with a freshly previewed day.</summary>
    /// <param name="day">The day to show.</param>
    protected void ApplyDay(Model_ReconciliationDay day)
    {
        DayState = day.State;
        SelectedDate = day.Date;
        Summary = day.Summary;
        FailureMessage = day.FailureReason;
        IsVisualUnavailable =
            day.Findings.Count != 0
            && day.Findings.Any(finding => finding.Outcome is Enum_ReconciliationOutcome.Error);

        RunIdentifier =
            day.Run is null
                ? string.Empty
                : day.Run.RunId.ToString("D", CultureInfo.InvariantCulture);
        VisualUserText = day.Run?.VisualUserId ?? string.Empty;
        RunDurationText =
            day.Run?.Duration is null or { TotalSeconds: < 1 }
                ? string.Empty
                : day.Run.Duration.Value.ToString(
                    @"m\:ss",
                    CultureInfo.InvariantCulture
                );

        Findings.Clear();

        foreach (Model_ReconciliationFinding finding in day.Findings)
        {
            Findings.Add(finding);
        }

        ApplyFilters();
        UpdateProgress();
        _shownDay = day;
        UpdateEmptyState();
        UpdateUnresolvedCount();
        SelectFirstReviewableLine();
    }

    /// <summary>
    /// Rebuilds the visible grid from the current filters. A written line is gone, so
    /// the grid only ever shows what is still open; a matching line is hidden until the
    /// operator asks for it through the outcome filter, so the day reads as the lines
    /// that still carry a decision (FR-043). A group header goes with its last row,
    /// because the groups are rebuilt from the rows that remain.
    /// </summary>
    protected void ApplyFilters()
    {
        IEnumerable<Model_ReconciliationFinding> open = Findings.Where(finding =>
            finding.State is not Enum_ReconciliationFindingState.Written
        );

        IEnumerable<Model_ReconciliationFinding> filtered = OutcomeFilter.HasValue
            ? open.Where(finding => finding.Outcome == OutcomeFilter.Value)
            : open.Where(finding => finding.Outcome is not Enum_ReconciliationOutcome.Unchanged);

        var tokens = Helper_SearchTokens.Split(TextFilter, SearchTokenDelimiter);
        foreach (var token in tokens)
        {
            filtered = filtered.Where(finding => MatchesTextFilter(finding, token));
        }

        VisibleFindings.Clear();

        foreach (Model_ReconciliationFinding finding in filtered)
        {
            VisibleFindings.Add(finding);
        }

        RebuildGroups();

        if (SelectedFinding is not null && VisibleFindings.Contains(SelectedFinding) is false)
        {
            SelectedFinding = null;
        }
    }

    private static bool MatchesTextFilter(Model_ReconciliationFinding finding, string token) =>
        finding.Row.PartId.Contains(token, StringComparison.OrdinalIgnoreCase)
        || finding.Row.PurchaseOrderNumber.Contains(token, StringComparison.OrdinalIgnoreCase);

    private void RebuildGroups()
    {
        GroupedFindings.Clear();
        GridRows.Clear();

        foreach (
            IGrouping<string, Model_ReconciliationFinding> group in VisibleFindings.GroupBy(
                finding =>
                    $"{finding.Row.PartId} · "
                    + finding.Row.TransactionDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)
            )
        )
        {
            bool isCollapsed = _collapsedGroupKeys.Contains(group.Key);
            var findingGroup = new Model_ReconciliationFindingGroup(group.Key, isCollapsed)
            {
                ToggleCommand = ToggleGroupCommand,
            };

            foreach (Model_ReconciliationFinding finding in group)
            {
                findingGroup.Add(finding);
            }

            GroupedFindings.Add(findingGroup);
            GridRows.Add(findingGroup);

            if (isCollapsed)
            {
                continue;
            }

            foreach (Model_ReconciliationFinding finding in findingGroup)
            {
                GridRows.Add(finding);
            }
        }
    }

    /// <summary>Recomputes the review cycle's position and size.</summary>
    protected void UpdateProgress()
    {
        IReadOnlyList<Model_ReconciliationFinding> reviewable = GetReviewableFindings();
        TotalLineCount = reviewable.Count;

        int index = reviewable
            .Select((finding, position) => (finding, position))
            .Where(entry => ReferenceEquals(entry.finding, SelectedFinding))
            .Select(entry => entry.position)
            .DefaultIfEmpty(-1)
            .First();

        CurrentLineIndex = index + 1;
        OnPropertyChanged(nameof(CyclePositionText));
        OnPropertyChanged(nameof(RunProvenanceText));
    }

    partial void OnVisualUserTextChanged(string value) =>
        OnPropertyChanged(nameof(RunProvenanceText));

    partial void OnRunDurationTextChanged(string value) =>
        OnPropertyChanged(nameof(RunProvenanceText));

    /// <summary>
    /// States the day in one sentence when the grid has nothing to show, and points at
    /// the outcome filter when the lines it describes are the matching ones the grid
    /// hides on purpose (FR-048, FR-043).
    /// </summary>
    /// <remarks>
    /// FR-048 names "all lines already match" and "all lines skipped" as separate
    /// page-level states. A skipped line is not a matched one, so folding them together
    /// told the operator a day they had just set aside was already correct.
    /// </remarks>
    private void UpdateEmptyState()
    {
        if (_shownDay is not Model_ReconciliationDay day)
        {
            EmptyStateMessage = string.Empty;
            return;
        }

        if (Findings.Count == 0)
        {
            EmptyStateMessage = day.HasActivity
                ? $"Every row saved for {day.Date:yyyy-MM-dd} was a reprint, so there is nothing to reconcile."
                : $"No receiving rows were saved for {day.Date:yyyy-MM-dd}.";
            return;
        }

        // A skipped line comes from two places, and only one of them is the operator:
        // the preview marks a row Skipped when it fails candidacy (no part, no purchase
        // order), while Skip() is the only thing that sets SkippedForRun. Keying this on
        // the outcome told a day of candidacy failures that the operator had skipped
        // them, and pointed at a reload that would mark them the same way again.
        bool everyLineSkipped = day.Findings.All(finding =>
            finding.State is Enum_ReconciliationFindingState.SkippedForRun
        );

        bool everyLineAlreadyMatches =
            everyLineSkipped is false
            && day.Findings.All(finding =>
                finding.Outcome is Enum_ReconciliationOutcome.Unchanged
            );

        // Every line that needed a decision has been written, so the grid is empty
        // because the work is done rather than because nothing loaded.
        bool everyLineClosed = day.Findings.All(finding =>
            finding.State is Enum_ReconciliationFindingState.Written
            || finding.Outcome is Enum_ReconciliationOutcome.Unchanged
        );

        if (everyLineSkipped)
        {
            EmptyStateMessage =
                $"Every line saved for {day.Date:yyyy-MM-dd} was skipped for this session, so nothing was written. Reload the day to review them again.";
            return;
        }

        if (everyLineAlreadyMatches is false && everyLineClosed)
        {
            EmptyStateMessage = $"Every line saved for {day.Date:yyyy-MM-dd} is done.";
            return;
        }

        // Once the operator has asked for the matching lines, they are on screen, so the
        // sentence telling them how to see those lines would be describing nothing.
        EmptyStateMessage =
            everyLineAlreadyMatches
            && OutcomeFilter is not Enum_ReconciliationOutcome.Unchanged
                ? $"Every line saved for {day.Date:yyyy-MM-dd} already matches where the material went. Choose the Unchanged outcome to see them."
                : string.Empty;
    }

    partial void OnTextFilterChanged(string value) => ApplyFilters();

    partial void OnOutcomeFilterChanged(Enum_ReconciliationOutcome? value)
    {
        OnPropertyChanged(nameof(OutcomeFilterChoice));
        ApplyFilters();
        UpdateEmptyState();
    }

    partial void OnSelectedFindingChanged(Model_ReconciliationFinding? value)
    {
        DestinationField = value?.ProposedLocation ?? string.Empty;
        OnPropertyChanged(nameof(HasSelectedFinding));
        OnPropertyChanged(nameof(HasNoSelectedFinding));
        OnPropertyChanged(nameof(SelectedGridRow));
        UpdateProgress();
    }

    /// <summary>True when a line is selected, so the detail pane can show it.</summary>
    public bool HasSelectedFinding => SelectedFinding is not null;

    /// <summary>True when nothing is selected, so the pane can show its placeholder.</summary>
    public bool HasNoSelectedFinding => SelectedFinding is null;

    /// <summary>
    /// The cycle position as one readable phrase, for the summary line. FR-044 needs the
    /// position and the session's accepted and skipped counts together, so the tally rides
    /// on the same phrase rather than on a second line the operator has to find.
    /// </summary>
    public string CyclePositionText =>
        TotalLineCount == 0
            ? SessionTallyText
        : CurrentLineIndex == 0 ? $"{TotalLineCount} to review   ·   {SessionTallyText}"
        : $"Line {CurrentLineIndex} of {TotalLineCount}   ·   {SessionTallyText}";

    /// <summary>What this session has written and set aside, in one phrase.</summary>
    private string SessionTallyText => $"{AcceptedCount} accepted, {SkippedCount} skipped";

    /// <summary>
    /// The quiet provenance line: cycle position, who moved the material in Infor
    /// Visual, and how long the pass took. Empty parts are omitted, so no separator
    /// is left dangling. The run identifier is shown in the summary strip beside the
    /// day, where it has its own copy action (FR-049).
    /// </summary>
    public string RunProvenanceText =>
        string.Join(
            "   ·   ",
            new[]
            {
                CyclePositionText,
                string.IsNullOrWhiteSpace(VisualUserText)
                    ? string.Empty
                    : $"Moved in Infor Visual by {VisualUserText}",
                RunDurationText,
            }.Where(part => string.IsNullOrWhiteSpace(part) is false)
        );

    /// <summary>True when the day carries a run, so the strip can offer its identifier.</summary>
    public bool HasRunIdentifier => string.IsNullOrWhiteSpace(RunIdentifier) is false;

    /// <summary>
    /// Copies the run identifier, so an operator reporting a problem can paste it into a
    /// ticket instead of reading it off the screen (FR-049).
    /// </summary>
    [RelayCommand]
    private void CopyRunIdentifier()
    {
        if (HasRunIdentifier is false)
        {
            return;
        }

        try
        {
            var dataPackage = new DataPackage();
            dataPackage.SetText(RunIdentifier);
            Clipboard.SetContent(dataPackage);

            ShowStatus("Run id copied.", InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Low,
                nameof(CopyRunIdentifier),
                nameof(ViewModel_ReconciliationMain)
            );
            ShowStatus("The run id could not be copied.", InfoBarSeverity.Warning);
        }
    }

    /// <summary>
    /// States the residual disagreement FR-024 requires on the page, or an empty string
    /// when the day's residual agrees with live on-hand.
    /// </summary>
    public string ResidualDisagreementText =>
        Summary.ResidualDisagreement
            ? "The day's residual does not agree with live on-hand, so those lines were not written. Check the balances before working this day."
            : string.Empty;

    /// <summary>True when the page must show the residual disagreement banner.</summary>
    public bool HasResidualDisagreement => Summary.ResidualDisagreement;

    /// <summary>
    /// The day's counts on one readable line. FR-049 requires every count to be
    /// visible, so all of them are named rather than shown as a bare number strip.
    /// </summary>
    public string SummaryLineText =>
        Summary.Scanned == 0
            ? "No receiving lines for this day."
            : string.Join(
                "  ·  ",
                $"{Summary.Scanned} lines",
                $"{Summary.Written} updated",
                $"{Summary.Unchanged} already correct",
                $"{Summary.Unresolved} need attention",
                $"{Summary.NotFound} not found",
                $"{Summary.Skipped} skipped",
                $"{Summary.Error} errors"
            );
}
