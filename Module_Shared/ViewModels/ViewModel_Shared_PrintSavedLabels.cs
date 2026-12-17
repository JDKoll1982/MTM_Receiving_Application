using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// The one print control for labels already saved on a module's label data table: it lists the rows, lets
/// the operator tick the ones to send, and prints them on the label the module owns.
/// </summary>
/// <remarks>
/// The module supplies the rows and the print itself, so this control never knows what a dunnage, receiving
/// or Volvo tag is. What it owns is the part every module shares: the list, the selection, the two print
/// actions (normal and, where the module has one, mini) and the one sentence the operator reads afterwards.
/// </remarks>
public partial class ViewModel_Shared_PrintSavedLabels : ObservableObject
{
    /// <summary>The settings category the control's own preference is kept under.</summary>
    public const string PreferenceCategory = "Printing";

    /// <summary>The key the current-user filter is kept under, per operator.</summary>
    public const string CurrentOperatorOnlyKey = "PrintSavedLabels.CurrentOperatorOnly";

    /// <summary>
    /// The key the "close once the labels are printed" preference is kept under, per operator. Off by
    /// default: an operator who printed one label may well be about to print the next.
    /// </summary>
    public const string CloseAfterPrintingKey = "PrintSavedLabels.CloseAfterPrinting";

    private readonly TaskCompletionSource _completion = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );

    private readonly IService_SettingsCoreFacade? _settings;
    private readonly IService_UserSessionManager? _sessionManager;

    private Func<CancellationToken, Task<IReadOnlyList<Model_PrintSavedLabelRow>>>? _loadRows;
    private Func<IReadOnlyList<Model_PrintSavedLabelRow>, bool, IntPtr, Task<Model_PrintJobResult>>? _printRows;

    /// <summary>
    /// Opens the module's own lot code card window for the ticked rows. Set by a module that offers the
    /// cards, and <c>null</c> everywhere else, which is why the button is absent rather than disabled.
    /// </summary>
    public Func<IReadOnlyList<Model_PrintSavedLabelRow>, Task>? ShowLotCodeCards { get; set; }

    /// <summary>Every row the module reported, before the current-user filter is applied.</summary>
    private readonly List<Model_PrintSavedLabelRowViewModel> _allRows = [];

    private readonly HashSet<string> _expandedGroupKeys = new(StringComparer.Ordinal);
    private bool _resetGroupExpansionOnNextApply;
    private bool _suppressFilterSave;
    private readonly IService_SearchTokenService? _searchTokenService;

    private char SearchTokenDelimiter =>
        _searchTokenService?.Delimiter ?? Helper_SearchTokens.DefaultDelimiter;

    /// <summary>Creates the control.</summary>
    /// <param name="settings">Where the current-user preference is kept, when the app has it.</param>
    /// <param name="sessionManager">Who is signed in, so the filter has an operator to keep.</param>
    /// <param name="searchTokenService">The user's multi-term search separator, when available.</param>
    public ViewModel_Shared_PrintSavedLabels(
        IService_SettingsCoreFacade? settings = null,
        IService_UserSessionManager? sessionManager = null,
        IService_SearchTokenService? searchTokenService = null
    )
    {
        _settings = settings;
        _sessionManager = sessionManager;
        _searchTokenService = searchTokenService;
    }

    /// <summary>The rows the module reports in database entry order, narrowed to the operator while that is on.</summary>
    [ObservableProperty]
    public partial ObservableCollection<Model_PrintSavedLabelRowViewModel> Rows { get; set; } = [];

    /// <summary>The visible rows split into their receiving sequences, each shown as a collapsible panel.</summary>
    [ObservableProperty]
    public partial ObservableCollection<Model_PrintSavedLabelGroupViewModel> Groups { get; set; } = [];

    /// <summary>The module whose label data table is shown, in the operator's words.</summary>
    [ObservableProperty]
    public partial string ModuleName { get; set; } = string.Empty;

    /// <summary>True when this module has a miniature label to offer as well.</summary>
    [ObservableProperty]
    public partial bool OffersMiniLabel { get; set; } = true;

    /// <summary>The sentence under the list: what is being read, or what the last job did.</summary>
    [ObservableProperty]
    public partial string StatusMessage { get; set; } = string.Empty;

    /// <summary>True while the rows are being read or a job is being sent.</summary>
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>
    /// What the control is doing while it is busy, in the operator's words. The window shows it under a
    /// progress bar, because preparing the pages takes a moment before the preview can open.
    /// </summary>
    [ObservableProperty]
    public partial string BusyText { get; set; } = string.Empty;

    /// <summary>How many rows the operator has ticked.</summary>
    [ObservableProperty]
    public partial int SelectedCount { get; set; }

    /// <summary>
    /// Whether only the signed-in operator's rows are listed. On by default and kept per operator, because
    /// an operator printing their own work is the ordinary case (FR-057).
    /// </summary>
    [ObservableProperty]
    public partial bool ShowOnlyMyLabels { get; set; } = true;

    /// <summary>
    /// Whether the window closes once a job has been sent and its preview has gone. Off by default and kept
    /// per operator, so the control stays open for the next label unless this operator asked otherwise.
    /// </summary>
    [ObservableProperty]
    public partial bool CloseAfterPrinting { get; set; }

    /// <summary>The operator the filter keeps, or zero when nobody is signed in.</summary>
    public int OperatorEmployeeNumber { get; private set; }

    /// <summary>
    /// The window this control is shown in. A preview the control opens is made modal over this window, so
    /// the rows cannot be re-ticked or the window navigated while the pages are being reviewed.
    /// </summary>
    public IntPtr OwnerWindowHandle { get; set; }

    /// <summary>True when there is an operator to filter by, so the switch is worth offering.</summary>
    public bool CanFilterByOperator => OperatorEmployeeNumber > 0;

    /// <summary>The window title. The module is shown as a badge beside it.</summary>
    public string Title => "Print Saved Labels";

    /// <summary>The sentence that says what the list is for.</summary>
    public string Description =>
        $"Rows saved on the {ModuleName} label data table. Tick the ones to print, then choose the label.";

    /// <summary>True when there is a row to choose at all.</summary>
    public bool HasRows => Rows.Count > 0;

    /// <summary>True when the list has nothing to show, so the empty state takes its place.</summary>
    public bool HasNoRows => !HasRows && !IsBusy;

    /// <summary>True when a job can be sent: rows are ticked and nothing is in flight.</summary>
    public bool CanPrint => HasRows && SelectedCount > 0 && !IsBusy;

    /// <summary>What the normal-label action says.</summary>
    public string PrintLabelText => "Print Normal Label";

    /// <summary>What the miniature-label action says.</summary>
    public string PrintMiniLabelText => "Print Mini Label";

    /// <summary>How many rows the list is showing, as the toolbar pill words it.</summary>
    public string SavedRowsText =>
        _allRows.Count == 0
            ? "0 saved row(s)"
            : Rows.Count == _allRows.Count
                ? $"{Rows.Count} saved row(s)"
                : $"{Rows.Count} of {_allRows.Count} saved row(s)";

    /// <summary>How many rows are ticked, as the toolbar pill words it.</summary>
    public string SelectedText => $"{SelectedCount} selected";

    /// <summary>The sum of the quantities on the ticked rows the table is showing.</summary>
    public decimal SelectedQuantityTotal =>
        Rows.Where(row => row.IsSelected).Sum(row => row.Row.Quantity);

    /// <summary>The grand total of the ticked rows, as the toolbar pill words it.</summary>
    public string SelectedTotalText =>
        $"Grand total: {SelectedQuantityTotal.ToString("0.##", CultureInfo.InvariantCulture)}";

    /// <summary>True while there is a sentence under the description to read.</summary>
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    /// <summary>
    /// True when at least one ticked row's label carries a lot code, so its lot also wants the cut-out
    /// cards. This is what turns the cards button on: a run with no marked lot has nothing to cut out.
    /// </summary>
    public bool SelectionNeedsLotCode =>
        Rows.Count(row => row.IsSelected && row.Row.RequiresLotCode) > 0;

    /// <summary>Whether the lot code card action is on show at all.</summary>
    public bool ShowsLotCodeCards => ShowLotCodeCards is not null && SelectionNeedsLotCode;

    /// <summary>Whether the lot code card action can be pressed: rows are ticked, some need a card, and none is busy.</summary>
    public bool CanShowLotCodeCards => ShowsLotCodeCards && !IsBusy;

    /// <summary>Whether the lot code card action takes room in the footer.</summary>
    public Microsoft.UI.Xaml.Visibility LotCodeCardsVisibility =>
        ShowsLotCodeCards
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>What the lot code card action says.</summary>
    public string LotCodeCardsText => "Lot Code Cards";

    /// <summary>
    /// What the operator typed into the search box, narrowing the list as it is typed. The box searches
    /// every column the row carries, including the ones the table does not show, so a heat lot or a part
    /// description finds the row it belongs to.
    /// </summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>The column tags the table's headings carry, which is how a sort request names a column.</summary>
    public const string LabelColumnKey = "Label";

    public const string PartColumnKey = "Part";

    public const string QuantityColumnKey = "Quantity";

    public const string LocationColumnKey = "Location";

    public const string PoNumberColumnKey = "PoNumber";

    public const string OperatorColumnKey = "Operator";

    public const string DayColumnKey = "Day";

    /// <summary>The column the rows are sorted by, or empty while they keep the module's own order.</summary>
    [ObservableProperty]
    public partial string SortColumn { get; set; } = string.Empty;

    /// <summary>True when the chosen column sorts ascending.</summary>
    [ObservableProperty]
    public partial bool SortAscending { get; set; } = true;

    /// <summary>True when the search box is narrowing the list.</summary>
    public bool HasActiveFilters => SearchText.Length > 0;

    /// <summary>Completes when the operator closes the window.</summary>
    public Task Completion => _completion.Task;

    /// <summary>True once at least one job has actually gone out from this window.</summary>
    public bool WasPrinted { get; private set; }

    /// <summary>
    /// Gives the control its module and its two delegates, then reads the rows.
    /// </summary>
    /// <param name="moduleName">The module whose label data table is shown.</param>
    /// <param name="offersMiniLabel">True when the module has a miniature label to offer.</param>
    /// <param name="loadRows">Reads the rows the module has saved.</param>
    /// <param name="printRows">
    /// Prints the chosen rows on the normal label, or the miniature one. The window handle is the one this
    /// control's window is in, so the preview it opens is modal over this window rather than the page behind.
    /// </param>
    /// <param name="showLotCodeCards">
    /// Opens the module's lot code card window for the chosen rows, when the module offers one. The action
    /// is absent from the footer when this is <c>null</c>, so a module without lot codes shows no button.
    /// </param>
    /// <returns>A task that completes when the list has been read.</returns>
    public async Task InitializeAsync(
        string moduleName,
        bool offersMiniLabel,
        Func<CancellationToken, Task<IReadOnlyList<Model_PrintSavedLabelRow>>> loadRows,
        Func<
            IReadOnlyList<Model_PrintSavedLabelRow>,
            bool,
            IntPtr,
            Task<Model_PrintJobResult>
        > printRows,
        Func<IReadOnlyList<Model_PrintSavedLabelRow>, Task>? showLotCodeCards = null
    )
    {
        ModuleName = moduleName ?? string.Empty;
        OffersMiniLabel = offersMiniLabel;
        _loadRows = loadRows ?? throw new ArgumentNullException(nameof(loadRows));
        _printRows = printRows ?? throw new ArgumentNullException(nameof(printRows));
        ShowLotCodeCards = showLotCodeCards;

        OperatorEmployeeNumber = _sessionManager?.CurrentSession?.User?.EmployeeNumber ?? 0;

        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(CanFilterByOperator));
        NotifyLotCodeCardsChanged();

        await LoadCurrentOperatorPreferenceAsync();
        await LoadAsync();
    }

    /// <summary>
    /// Opens the module's lot code card window for the rows the operator ticked, so the lots behind them can
    /// be cut out and attached without leaving the print control.
    /// </summary>
    /// <returns>A task that completes when the module's window has closed.</returns>
    [RelayCommand(CanExecute = nameof(CanShowLotCodeCards))]
    private async Task ShowLotCodeCardsAsync()
    {
        if (ShowLotCodeCards is null)
        {
            return;
        }

        var chosen = GetSelectedRowsInEntryOrder();

        if (chosen.Count == 0)
        {
            StatusMessage = "Tick the labels whose lot needs card copies.";
            return;
        }

        await ShowLotCodeCards(chosen);
    }

    /// <summary>Reads the module's rows again, keeping what the operator has already ticked.</summary>
    /// <returns>A task that completes when the list has been read.</returns>
    [RelayCommand]
    public async Task RefreshAsync() => await LoadAsync();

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

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilters();
        OnPropertyChanged(nameof(HasActiveFilters));
        ClearFiltersCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Sorts the list by one column, which the table's own headings call. The heading decides the
    /// direction, so the same column asked for again flips it.
    /// </summary>
    /// <param name="columnKey">The column tag, one of the <c>…ColumnKey</c> constants.</param>
    /// <param name="ascending">True to sort lowest or A first, false for the reverse.</param>
    public void SortBy(string columnKey, bool ascending)
    {
        SortColumn = columnKey ?? string.Empty;
        SortAscending = ascending;
        ApplyFilters();
    }

    /// <summary>
    /// Clears the search box, leaving the current-user switch alone. The column filters the table used to
    /// carry are gone: the one search box already covers every column, shown or not.
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasActiveFilters))]
    private void ClearFilters()
    {
        SearchText = string.Empty;

        ApplyFilters();
    }

    partial void OnStatusMessageChanged(string value) =>
        OnPropertyChanged(nameof(HasStatusMessage));

    /// <summary>
    /// Reads the operator's two stored preferences: the current-user filter, which is on unless this
    /// operator turned it off, and whether the window closes after printing, which is off unless they
    /// turned it on. A store that cannot answer, or that has never been written, leaves both defaults.
    /// </summary>
    private async Task LoadCurrentOperatorPreferenceAsync()
    {
        if (_settings is null || OperatorEmployeeNumber <= 0)
        {
            return;
        }

        _suppressFilterSave = true;

        try
        {
            var stored = await _settings.GetSettingAsync(
                PreferenceCategory,
                CurrentOperatorOnlyKey,
                OperatorEmployeeNumber
            );

            if (stored.IsSuccess && !string.IsNullOrWhiteSpace(stored.Data?.Value))
            {
                ShowOnlyMyLabels =
                    !bool.TryParse(stored.Data.Value, out var onlyCurrentOperator)
                    || onlyCurrentOperator;
            }

            var closeAfterPrinting = await _settings.GetSettingAsync(
                PreferenceCategory,
                CloseAfterPrintingKey,
                OperatorEmployeeNumber
            );

            if (closeAfterPrinting.IsSuccess && !string.IsNullOrWhiteSpace(closeAfterPrinting.Data?.Value))
            {
                CloseAfterPrinting =
                    bool.TryParse(closeAfterPrinting.Data.Value, out var closes)
                    && closes;
            }
        }
        catch (Exception ex)
        {
            // The preference is a convenience: a store that cannot answer leaves the default in place.
            System.Diagnostics.Debug.WriteLine(ex);
        }
        finally
        {
            _suppressFilterSave = false;
        }
    }

    /// <summary>Keeps the current-user filter for this operator, so the next visit opens on it.</summary>
    private Task SaveCurrentOperatorPreferenceAsync() =>
        SavePreferenceAsync(CurrentOperatorOnlyKey, ShowOnlyMyLabels);

    /// <summary>Keeps the close-after-printing choice for this operator, so the next visit opens on it.</summary>
    private Task SaveCloseAfterPrintingPreferenceAsync() =>
        SavePreferenceAsync(CloseAfterPrintingKey, CloseAfterPrinting);

    private async Task SavePreferenceAsync(string key, bool value)
    {
        if (_settings is null || OperatorEmployeeNumber <= 0)
        {
            return;
        }

        try
        {
            await _settings.SetSettingAsync(
                PreferenceCategory,
                key,
                value ? "true" : "false",
                OperatorEmployeeNumber
            );
        }
        catch (Exception ex)
        {
            // A preference that could not be kept must not break the list the operator is working in.
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    partial void OnShowOnlyMyLabelsChanged(bool value)
    {
        ApplyFilters();

        if (!_suppressFilterSave)
        {
            _ = SaveCurrentOperatorPreferenceAsync();
        }
    }

    partial void OnCloseAfterPrintingChanged(bool value)
    {
        if (!_suppressFilterSave)
        {
            _ = SaveCloseAfterPrintingPreferenceAsync();
        }
    }

    partial void OnRowsChanged(ObservableCollection<Model_PrintSavedLabelRowViewModel> value)
    {
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(HasNoRows));
        OnPropertyChanged(nameof(SavedRowsText));
        OnPropertyChanged(nameof(CanPrint));
        Recount();
    }

    /// <summary>
    /// Rebuilds the visible list from every row the module reported: the current-user switch and the search
    /// box narrow it, rows are split into their receiving sequences, and the chosen column orders what is
    /// left. Each row's tick lives on the row, so switching a filter keeps it, and the list redraws once
    /// because the collection instances are replaced.
    /// </summary>
    private void ApplyFilters()
    {
        var tokens = Helper_SearchTokens.Split(SearchText, SearchTokenDelimiter);

        var visible = _allRows
            .Where(row =>
                (!ShowOnlyMyLabels || OperatorEmployeeNumber <= 0
                    || row.OperatorEmployeeNumber == OperatorEmployeeNumber)
                && tokens.All(token => MatchesSearch(row, token))
            )
            .ToList();

        var groups = BuildGroups(visible);

        DetachGroups();
        Rows = new ObservableCollection<Model_PrintSavedLabelRowViewModel>(
            groups.SelectMany(group => group.Rows)
        );
        Groups = new ObservableCollection<Model_PrintSavedLabelGroupViewModel>(groups);

        foreach (var group in Groups)
        {
            group.PropertyChanged += OnGroupPropertyChanged;
        }

        OnPropertyChanged(nameof(HasActiveFilters));
    }

    private List<Model_PrintSavedLabelGroupViewModel> BuildGroups(
        IReadOnlyList<Model_PrintSavedLabelRowViewModel> visible
    )
    {
        var grouped = visible
            .GroupBy(GroupKeyFor, StringComparer.Ordinal)
            .Select(group =>
                (
                    Key: group.Key,
                    Rows: Order(group).ToList()
                )
            )
            .ToList();

        if (!string.IsNullOrEmpty(SortColumn))
        {
            var firstRows = grouped.Select(group => group.Rows[0]).ToList();
            var rank = Order(firstRows)
                .Select((row, index) => (row.Row.SourceRowId, index))
                .ToDictionary(item => item.SourceRowId, item => item.index, StringComparer.Ordinal);

            grouped = grouped
                .OrderBy(group => rank[group.Rows[0].Row.SourceRowId])
                .ToList();
        }

        if (_resetGroupExpansionOnNextApply)
        {
            _expandedGroupKeys.Clear();
            var newestKey = FindNewestGroupKey(grouped);
            if (newestKey is not null)
            {
                _expandedGroupKeys.Add(newestKey);
            }

            _resetGroupExpansionOnNextApply = false;
        }

        return grouped
            .Select(group => new Model_PrintSavedLabelGroupViewModel(
                group.Key,
                BuildGroupTitle(group.Rows),
                _expandedGroupKeys.Contains(group.Key),
                group.Rows
            ))
            .ToList();
    }

    private static string GroupKeyFor(Model_PrintSavedLabelRowViewModel row) =>
        !string.IsNullOrWhiteSpace(row.Row.GroupKey)
            ? row.Row.GroupKey
            : string.IsNullOrWhiteSpace(row.PartId)
                ? "saved-labels"
                : row.PartId;

    private static string? FindNewestGroupKey(
        IReadOnlyList<(string Key, List<Model_PrintSavedLabelRowViewModel> Rows)> groups
    )
    {
        string? newestKey = null;
        var newestTimestamp = DateTime.MinValue;

        foreach (var group in groups)
        {
            var timestamp = group
                .Rows.Max(row => row.Row.GroupTimestamp ?? row.Row.WorkDate.ToDateTime(TimeOnly.MinValue));

            if (newestKey is null || timestamp >= newestTimestamp)
            {
                newestKey = group.Key;
                newestTimestamp = timestamp;
            }
        }

        return newestKey;
    }

    private static string BuildGroupTitle(IReadOnlyList<Model_PrintSavedLabelRowViewModel> rows)
    {
        var firstRow = rows[0];
        var part = string.IsNullOrWhiteSpace(firstRow.PartId) ? "Saved labels" : firstRow.PartId;
        var count = rows.Count == 1 ? "1 label" : $"{rows.Count} labels";

        return firstRow.Row.GroupTimestamp is { } timestamp
            ? $"{part} — {count} · {timestamp.ToString("MM/dd HH:mm", CultureInfo.InvariantCulture)}"
            : $"{part} — {count}";
    }

    private void DetachGroups()
    {
        foreach (var group in Groups)
        {
            group.PropertyChanged -= OnGroupPropertyChanged;
            group.Detach();
        }
    }

    private void OnGroupPropertyChanged(
        object? sender,
        System.ComponentModel.PropertyChangedEventArgs e
    )
    {
        if (
            sender is not Model_PrintSavedLabelGroupViewModel group
            || e.PropertyName != nameof(Model_PrintSavedLabelGroupViewModel.IsExpanded)
        )
        {
            return;
        }

        if (group.IsExpanded)
        {
            _expandedGroupKeys.Add(group.Key);
        }
        else
        {
            _expandedGroupKeys.Remove(group.Key);
        }
    }

    /// <summary>
    /// Searches every column the row carries, not only the ones the table shows: the heat or lot, the part
    /// description, the quantity and the day are all findable, so a handler who knows one of them can reach
    /// the row without a second filter box.
    /// </summary>
    /// <param name="row">The row being tested.</param>
    /// <param name="wanted">One search term, already trimmed and non-empty.</param>
    private static bool MatchesSearch(Model_PrintSavedLabelRowViewModel row, string wanted)
    {
        return Contains(row.LabelNumber, wanted)
            || Contains(row.PartId, wanted)
            || Contains(row.Row.PartDescription, wanted)
            || Contains(row.VendorName, wanted)
            || Contains(row.Row.QuantityText, wanted)
            || Contains(row.Location, wanted)
            || Contains(row.PoNumber, wanted)
            || Contains(row.Row.HeatLotNumber, wanted)
            || Contains(row.Row.PackageSummaryText, wanted)
            || Contains(row.OperatorText, wanted)
            || Contains(row.WorkDateText, wanted)
            || Contains(row.Row.SourceRowId, wanted);
    }

    /// <summary>
    /// The rows in the order the table asks for. With no column chosen the module's own order stands, which
    /// is the order the rows were entered into the database. <c>OrderBy</c> is stable, so equal values
    /// keep that order.
    /// </summary>
    private IReadOnlyList<Model_PrintSavedLabelRowViewModel> Order(
        IEnumerable<Model_PrintSavedLabelRowViewModel> rows
    ) =>
        SortColumn switch
        {
            LabelColumnKey => Sort(rows, LabelSortKey),
            PartColumnKey => Sort(rows, row => row.PartId),
            QuantityColumnKey => Sort(rows, row => row.Row.Quantity),
            LocationColumnKey => Sort(rows, row => row.Location),
            PoNumberColumnKey => Sort(rows, row => row.PoNumber),
            OperatorColumnKey => Sort(rows, row => row.OperatorEmployeeNumber),
            DayColumnKey => Sort(rows, row => row.Row.WorkDate),
            _ => rows.ToList(),
        };

    private IReadOnlyList<Model_PrintSavedLabelRowViewModel> Sort<TKey>(
        IEnumerable<Model_PrintSavedLabelRowViewModel> rows,
        Func<Model_PrintSavedLabelRowViewModel, TKey> key
    ) =>
        SortAscending
            ? rows.OrderBy(key).ToList()
            : rows.OrderByDescending(key).ToList();

    /// <summary>
    /// A label number sorts as a number when it is one, so "2" comes before "10"; anything that is not a
    /// number sorts after the numbers, by text.
    /// </summary>
    private static (int Number, string Text) LabelSortKey(
        Model_PrintSavedLabelRowViewModel row
    ) =>
        int.TryParse(
            row.LabelNumber,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var number
        )
            ? (number, string.Empty)
            : (int.MaxValue, row.LabelNumber ?? string.Empty);

    /// <summary>An empty filter matches everything; otherwise the text has to appear in the value.</summary>
    private static bool Contains(string? value, string? wanted) =>
        string.IsNullOrEmpty(wanted)
        || (value is not null && value.Contains(wanted, StringComparison.OrdinalIgnoreCase));

    /// <summary>Sends the ticked rows on the module's normal label.</summary>
    /// <returns>A task that completes when the job has been reported.</returns>
    [RelayCommand]
    private async Task PrintNormalLabelAsync() => await PrintAsync(isMini: false);

    /// <summary>Sends the ticked rows on the module's miniature label.</summary>
    /// <returns>A task that completes when the job has been reported.</returns>
    [RelayCommand]
    private async Task PrintMiniLabelAsync() => await PrintAsync(isMini: true);

    /// <summary>Closes the window without sending anything further.</summary>
    [RelayCommand]
    private void Dismiss() => _completion.TrySetResult();

    private async Task LoadAsync()
    {
        if (_loadRows is null)
        {
            return;
        }

        var ticked = _allRows
            .Where(row => row.IsSelected)
            .Select(row => row.Row.SourceRowId)
            .ToHashSet(StringComparer.Ordinal);

        IsBusy = true;
        BusyText = $"Reading the rows saved on the {ModuleName} label data table…";
        StatusMessage = $"Reading the rows saved on the {ModuleName} label data table…";

        try
        {
            var loaded = await _loadRows(CancellationToken.None);

            DetachRows();
            _allRows.Clear();

            foreach (var row in loaded ?? (Model_PrintSavedLabelRow[])[])
            {
                var line = new Model_PrintSavedLabelRowViewModel(row)
                {
                    IsSelected = ticked.Contains(row.SourceRowId),
                };

                line.PropertyChanged += OnRowPropertyChanged;
                _allRows.Add(line);
            }

            _resetGroupExpansionOnNextApply = true;
            ApplyFilters();

            StatusMessage =
                _allRows.Count == 0
                    ? "There are no saved rows to print."
                    : Rows.Count == _allRows.Count
                        ? $"{Rows.Count} saved row(s)."
                        : $"{Rows.Count} of {_allRows.Count} saved row(s) shown.";
        }
        catch (Exception exception)
        {
            DetachRows();
            _allRows.Clear();
            ApplyFilters();
            StatusMessage = $"The saved rows could not be read: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(HasRows));
            OnPropertyChanged(nameof(HasNoRows));
        }
    }

    /// <summary>
    /// The ticked rows in the module's own order, which is the order the rows were entered into the
    /// database, so a column sort or search on the table never changes the order the labels print in.
    /// </summary>
    private IReadOnlyList<Model_PrintSavedLabelRow> GetSelectedRowsInEntryOrder()
    {
        var selectedIds = Rows
            .Where(row => row.IsSelected)
            .Select(row => row.Row.SourceRowId)
            .ToHashSet(StringComparer.Ordinal);

        return _allRows
            .Where(row => selectedIds.Contains(row.Row.SourceRowId))
            .Select(row => row.Row)
            .ToList();
    }

    private async Task PrintAsync(bool isMini)
    {
        if (_printRows is null || IsBusy)
        {
            return;
        }

        var chosen = GetSelectedRowsInEntryOrder();

        if (chosen.Count == 0)
        {
            StatusMessage = "Tick at least one row to print.";
            return;
        }

        IsBusy = true;
        BusyText = isMini
            ? $"Preparing {chosen.Count} row(s) on the miniature label. The preview opens when the pages are ready…"
            : $"Preparing {chosen.Count} row(s) on the normal label. The preview opens when the pages are ready…";

        try
        {
            var result = await _printRows(chosen, isMini, OwnerWindowHandle);

            StatusMessage = Helper_SharedPrintResultText.Describe(result);
            WasPrinted |= result.Outcome == Enum_PrintJobOutcome.Sent;

            // The print only returns once its preview has gone, so a sent job means the operator has seen
            // it through. A preview that was dismissed sent nothing and leaves the window open.
            if (CloseAfterPrinting && result.Outcome == Enum_PrintJobOutcome.Sent)
            {
                Dismiss();
            }
        }
        catch (Exception exception)
        {
            StatusMessage = $"The labels could not be printed: {exception.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OnRowPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Model_PrintSavedLabelRowViewModel.IsSelected))
        {
            Recount();
        }
    }

    private void DetachRows()
    {
        foreach (var row in _allRows)
        {
            row.PropertyChanged -= OnRowPropertyChanged;
        }
    }

    private void Recount()
    {
        SelectedCount = Rows.Count(row => row.IsSelected);

        OnPropertyChanged(nameof(CanPrint));
        OnPropertyChanged(nameof(SelectedText));
        OnPropertyChanged(nameof(SelectedQuantityTotal));
        OnPropertyChanged(nameof(SelectedTotalText));
        NotifyLotCodeCardsChanged();
    }

    /// <summary>
    /// Tells the footer whether the lot code card action is on show, and whether it can be pressed. The
    /// action appears the moment a marked lot is ticked and goes when the last one is cleared.
    /// </summary>
    private void NotifyLotCodeCardsChanged()
    {
        OnPropertyChanged(nameof(SelectionNeedsLotCode));
        OnPropertyChanged(nameof(ShowsLotCodeCards));
        OnPropertyChanged(nameof(CanShowLotCodeCards));
        OnPropertyChanged(nameof(LotCodeCardsVisibility));
        ShowLotCodeCardsCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedCountChanged(int value) => OnPropertyChanged(nameof(SelectedText));

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanPrint));
        OnPropertyChanged(nameof(HasNoRows));
        NotifyLotCodeCardsChanged();
    }
}

