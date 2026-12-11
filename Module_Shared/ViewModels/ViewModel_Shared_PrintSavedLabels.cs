using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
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

    private readonly TaskCompletionSource _completion = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );

    private readonly IService_SettingsCoreFacade? _settings;
    private readonly IService_UserSessionManager? _sessionManager;

    private Func<CancellationToken, Task<IReadOnlyList<Model_PrintSavedLabelRow>>>? _loadRows;
    private Func<IReadOnlyList<Model_PrintSavedLabelRow>, bool, Task<Model_PrintJobResult>>? _printRows;

    /// <summary>
    /// Opens the module's own lot code card window for the ticked rows. Set by a module that offers the
    /// cards, and <c>null</c> everywhere else, which is why the button is absent rather than disabled.
    /// </summary>
    public Func<IReadOnlyList<Model_PrintSavedLabelRow>, Task>? ShowLotCodeCards { get; set; }

    /// <summary>Every row the module reported, before the current-user filter is applied.</summary>
    private readonly List<Model_PrintSavedLabelRowViewModel> _allRows = [];

    private bool _suppressFilterSave;

    /// <summary>Creates the control.</summary>
    /// <param name="settings">Where the current-user preference is kept, when the app has it.</param>
    /// <param name="sessionManager">Who is signed in, so the filter has an operator to keep.</param>
    public ViewModel_Shared_PrintSavedLabels(
        IService_SettingsCoreFacade? settings = null,
        IService_UserSessionManager? sessionManager = null
    )
    {
        _settings = settings;
        _sessionManager = sessionManager;
    }

    /// <summary>The rows the module reports, newest first, narrowed to the operator while that is on.</summary>
    [ObservableProperty]
    private ObservableCollection<Model_PrintSavedLabelRowViewModel> _rows = [];

    /// <summary>The module whose label data table is shown, in the operator's words.</summary>
    [ObservableProperty]
    private string _moduleName = string.Empty;

    /// <summary>True when this module has a miniature label to offer as well.</summary>
    [ObservableProperty]
    private bool _offersMiniLabel = true;

    /// <summary>The sentence under the list: what is being read, or what the last job did.</summary>
    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>True while the rows are being read or a job is being sent.</summary>
    [ObservableProperty]
    private bool _isBusy;

    /// <summary>
    /// What the control is doing while it is busy, in the operator's words. The window shows it under a
    /// progress bar, because preparing the pages takes a moment before the preview can open.
    /// </summary>
    [ObservableProperty]
    private string _busyText = string.Empty;

    /// <summary>How many rows the operator has ticked.</summary>
    [ObservableProperty]
    private int _selectedCount;

    /// <summary>
    /// Whether only the signed-in operator's rows are listed. On by default and kept per operator, because
    /// an operator printing their own work is the ordinary case (FR-057).
    /// </summary>
    [ObservableProperty]
    private bool _showOnlyMyLabels = true;

    /// <summary>The operator the filter keeps, or zero when nobody is signed in.</summary>
    public int OperatorEmployeeNumber { get; private set; }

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
    public string SavedRowsText => $"{Rows.Count} saved row(s)";

    /// <summary>How many rows are ticked, as the toolbar pill words it.</summary>
    public string SelectedText => $"{SelectedCount} selected";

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

    /// <summary>What the operator typed into the search box, narrowing the list as it is typed.</summary>
    [ObservableProperty]
    private string _searchText = string.Empty;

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
    /// <param name="printRows">Prints the chosen rows on the normal label, or the miniature one.</param>
    /// <param name="showLotCodeCards">
    /// Opens the module's lot code card window for the chosen rows, when the module offers one. The action
    /// is absent from the footer when this is <c>null</c>, so a module without lot codes shows no button.
    /// </param>
    /// <returns>A task that completes when the list has been read.</returns>
    public async Task InitializeAsync(
        string moduleName,
        bool offersMiniLabel,
        Func<CancellationToken, Task<IReadOnlyList<Model_PrintSavedLabelRow>>> loadRows,
        Func<IReadOnlyList<Model_PrintSavedLabelRow>, bool, Task<Model_PrintJobResult>> printRows,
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

        var chosen = Rows.Where(row => row.IsSelected).Select(row => row.Row).ToList();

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

    partial void OnSearchTextChanged(string value) => ApplyFilters();

    partial void OnStatusMessageChanged(string value) =>
        OnPropertyChanged(nameof(HasStatusMessage));

    /// <summary>
    /// Reads the operator's stored preference for the current-user filter. A store that cannot answer, or
    /// that has never been written, leaves the filter on, which is the ordinary case.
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
    private async Task SaveCurrentOperatorPreferenceAsync()
    {
        if (_settings is null || OperatorEmployeeNumber <= 0)
        {
            return;
        }

        try
        {
            await _settings.SetSettingAsync(
                PreferenceCategory,
                CurrentOperatorOnlyKey,
                ShowOnlyMyLabels ? "true" : "false",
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

    partial void OnRowsChanged(ObservableCollection<Model_PrintSavedLabelRowViewModel> value)
    {
        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(HasNoRows));
        OnPropertyChanged(nameof(SavedRowsText));
        OnPropertyChanged(nameof(CanPrint));
        Recount();
    }
    /// <summary>
    /// Rebuilds the visible list from every row the module reported, applying the current-user filter and
    /// the search box. Each row's tick lives on the row, so switching a filter keeps it, and the list
    /// redraws once because the collection instance is replaced.
    /// </summary>
    private void ApplyFilters()
    {
        var wanted = SearchText?.Trim() ?? string.Empty;

        var visible = _allRows.Where(row =>
            (!ShowOnlyMyLabels || OperatorEmployeeNumber <= 0
                || row.OperatorEmployeeNumber == OperatorEmployeeNumber)
            && (
                wanted.Length == 0
                || Contains(row.LabelNumber, wanted)
                || Contains(row.PartId, wanted)
                || Contains(row.PoNumber, wanted)
                || Contains(row.Location, wanted)
            )
        );

        Rows = new ObservableCollection<Model_PrintSavedLabelRowViewModel>(visible);
    }

    private static bool Contains(string? value, string wanted) =>
        value is not null && value.Contains(wanted, StringComparison.OrdinalIgnoreCase);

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

            foreach (var row in loaded ?? [])
            {
                var line = new Model_PrintSavedLabelRowViewModel(row)
                {
                    IsSelected = ticked.Contains(row.SourceRowId),
                };

                line.PropertyChanged += OnRowPropertyChanged;
                _allRows.Add(line);
            }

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

    private async Task PrintAsync(bool isMini)
    {
        if (_printRows is null || IsBusy)
        {
            return;
        }

        var chosen = Rows.Where(row => row.IsSelected).Select(row => row.Row).ToList();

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
            var result = await _printRows(chosen, isMini);

            StatusMessage = Helper_SharedPrintResultText.Describe(result);
            WasPrinted |= result.Outcome == Enum_PrintJobOutcome.Sent;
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

