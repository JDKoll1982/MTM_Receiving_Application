using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DevWinUI;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Shared.Models.Master;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// Owns every decision behind the shared master label dialog: which rows may be selected, how a
/// pending label is built, and how one Save &amp; Print writes the queue before launching LabelView.
/// </summary>
public partial class ViewModel_Shared_MasterLabelDialog : ObservableObject
{
    private const string GuidanceText = "Select one or more rows to create a master label.";

    private readonly IService_MasterLabelData _masterLabelData;
    private readonly IService_LabelViewLauncher _labelViewLauncher;

    /// <summary>
    /// Reads archived rows for a date range. Null when the calling module has no history to offer,
    /// which hides the load action.
    /// </summary>
    private Func<DateOnly, DateOnly, string?, Task<IReadOnlyList<Model_MasterLabelSourceRow>>>?
        _historyLoader;

    /// <summary>
    /// Reads the distinct part numbers the live queue and the archive hold for a date range. Null
    /// when the calling module cannot offer them, which leaves the suggestions on the loaded rows.
    /// </summary>
    private Func<DateOnly, DateOnly, Task<IReadOnlyList<string>>>? _partSuggestionLoader;

    private IReadOnlyList<string> _rangePartSuggestions = Array.Empty<string>();

    [ObservableProperty]
    private string _module = string.Empty;

    [ObservableProperty]
    private int _operatorEmployeeNumber;

    [ObservableProperty]
    private string _operatorName = string.Empty;

    [ObservableProperty]
    private string _masterLabelPath = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Model_MasterLabelSourceRowViewModel> _sourceRows = new();

    /// <summary>
    /// Every row the dialog was given. <see cref="SourceRows"/> is the filtered view of this, so a
    /// filter change never has to go back to the database.
    /// </summary>
    private readonly List<Model_MasterLabelSourceRowViewModel> _allRows = new();

    [ObservableProperty]
    private string _filterPart = string.Empty;

    /// <summary>
    /// Part numbers the search box offers while the operator types, drawn from the rows already
    /// loaded so the suggestion list can never name a part with nothing behind it.
    /// </summary>
    [ObservableProperty]
    private ObservableCollection<string> _partSuggestions = new();

    [ObservableProperty]
    private DateTimeOffset? _filterFrom;

    [ObservableProperty]
    private DateTimeOffset? _filterTo;

    [ObservableProperty]
    private ObservableCollection<Model_MasterLabelPendingViewModel> _pendingLabels = new();

    [ObservableProperty]
    private int _unassignedCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPendingLabels))]
    [NotifyPropertyChangedFor(nameof(HasNoPendingLabels))]
    [NotifyPropertyChangedFor(nameof(CanSaveAndPrint))]
    private int _pendingCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAddMasterLabel))]
    private int _selectedCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSaveAndPrint))]
    [NotifyPropertyChangedFor(nameof(CanAddMasterLabel))]
    private bool _isSaving;

    /// <summary>True while no save is in flight and at least one label is waiting to be printed.</summary>
    public bool CanSaveAndPrint => !IsSaving && PendingCount > 0;

    /// <summary>True while at least one row is ticked, so Add Master Label can build a label.</summary>
    public bool CanAddMasterLabel => !IsSaving && SelectedCount > 0;

    /// <summary>Shows the pending-label list; the empty state takes its place when nothing is built.</summary>
    public bool HasPendingLabels => PendingCount > 0;

    /// <summary>Shows the empty state that explains how the first label is built.</summary>
    public bool HasNoPendingLabels => PendingCount == 0;

    /// <summary>Shows the row list, which the no-match note replaces when a filter hides everything.</summary>
    [ObservableProperty]
    private bool _hasVisibleRows;

    /// <summary>Shows the note that says the filter matched nothing.</summary>
    [ObservableProperty]
    private bool _hasNoVisibleRows;

    /// <summary>True when the calling module can supply archived rows, which shows the load action.</summary>
    [ObservableProperty]
    private bool _canLoadHistory;

    [ObservableProperty]
    private string _statusMessage = GuidanceText;

    [ObservableProperty]
    private Enum_MasterLabelStatus _statusTone = Enum_MasterLabelStatus.Guidance;

    /// <summary>
    /// The footer's dismiss label. It reads Cancel until something is saved, then Close, because
    /// there is nothing left to discard.
    /// </summary>
    [ObservableProperty]
    private string _closeButtonText = "Cancel";

    /// <summary>
    /// The next label index for this session. It only ever moves forward, so removing a card
    /// never lets a later add reuse an index that is already on a card.
    /// </summary>
    private int _nextLabelIndex = 1;

    public ViewModel_Shared_MasterLabelDialog(
        IService_MasterLabelData masterLabelData,
        IService_LabelViewLauncher labelViewLauncher
    )
    {
        _masterLabelData =
            masterLabelData ?? throw new ArgumentNullException(nameof(masterLabelData));
        _labelViewLauncher =
            labelViewLauncher ?? throw new ArgumentNullException(nameof(labelViewLauncher));
    }

    public async Task InitializeAsync(
        string module,
        int operatorEmployeeNumber,
        string operatorName,
        IReadOnlyList<Model_MasterLabelSourceRow> rows,
        string masterLabelPath,
        Func<
            DateOnly,
            DateOnly,
            string?,
            Task<IReadOnlyList<Model_MasterLabelSourceRow>>
        >? historyLoader = null,
        Func<DateOnly, DateOnly, Task<IReadOnlyList<string>>>? partSuggestionLoader = null
    )
    {
        _historyLoader = historyLoader;
        _partSuggestionLoader = partSuggestionLoader;
        CanLoadHistory = historyLoader is not null;
        Module = module;
        OperatorEmployeeNumber = operatorEmployeeNumber;
        OperatorName = operatorName;
        MasterLabelPath = masterLabelPath ?? string.Empty;
        StatusMessage = GuidanceText;
        StatusTone = Enum_MasterLabelStatus.Guidance;
        CloseButtonText = "Cancel";
        IsSaving = false;

        DetachSourceRows();
        _allRows.Clear();
        _allRows.AddRange(
            (rows ?? Array.Empty<Model_MasterLabelSourceRow>()).Select(
                row => new Model_MasterLabelSourceRowViewModel(row)
            )
        );

        foreach (var row in _allRows)
        {
            row.PropertyChanged += OnSourceRowPropertyChanged;
        }

        FilterPart = string.Empty;
        ApplyDefaultDateRange();
        ApplyFilter();

        PendingLabels = new ObservableCollection<Model_MasterLabelPendingViewModel>();
        _nextLabelIndex = 1;

        RefreshCounts();
        await RefreshSuggestionsAsync();

        if (_allRows.Count == 0 && _historyLoader is not null)
        {
            // The label data was just cleared, so the archive is the only place left to read from.
            await LoadRowsAsync();
        }

        return;
    }

    /// <summary>
    /// Reloads the part suggestions for the selected range. Both the live queue and the archive
    /// contribute, so a part the operator finished earlier still suggests. A failed read is
    /// ignored: suggestions are a convenience and must never block typing.
    /// </summary>
    public async Task RefreshSuggestionsAsync()
    {
        if (_partSuggestionLoader is null || FilterFrom is not { } from || FilterTo is not { } to)
        {
            return;
        }

        if (to.Date < from.Date)
        {
            return;
        }

        try
        {
            var parts = await _partSuggestionLoader(
                DateOnly.FromDateTime(from.Date),
                DateOnly.FromDateTime(to.Date)
            );

            _rangePartSuggestions = parts ?? Array.Empty<string>();
        }
        catch (Exception)
        {
            _rangePartSuggestions = Array.Empty<string>();
        }

        ApplyFilter();
    }

    [RelayCommand]
    private async Task AddMasterLabelAsync()
    {
        var selected = SourceRows.Where(row => row.IsSelected && !row.IsAssigned).ToList();

        if (selected.Count == 0)
        {
            StatusMessage = "Select at least one row to add a master label.";
            StatusTone = Enum_MasterLabelStatus.Warning;
            return;
        }

        var differingFields = BuildDifferingFields(selected);
        if (differingFields.Count > 0)
        {
            StatusMessage =
                "Selected rows must share the same PO number, part number, location, work date and operator. "
                + $"Differing fields: {string.Join(", ", differingFields)}.";
            StatusTone = Enum_MasterLabelStatus.Warning;
            return;
        }

        var sourceRows = selected.ConvertAll(row => row.SourceRow);
        var pieceQuantity = sourceRows.Sum(row => row.WeightQuantity);
        if (pieceQuantity <= 0)
        {
            StatusMessage = "The selected rows have no positive quantity to print.";
            StatusTone = Enum_MasterLabelStatus.Warning;
            return;
        }

        var first = sourceRows[0];
        var pending = new Model_MasterLabelPendingViewModel(
            Module,
            OperatorEmployeeNumber,
            OperatorName,
            first.WorkDate,
            first.PoNumber,
            first.PartId,
            first.Location,
            sourceRows,
            _nextLabelIndex,
            RemovePendingLabelCommand
        );

        _nextLabelIndex++;
        PendingLabels.Add(pending);

        foreach (var row in selected)
        {
            row.IsAssigned = true;
            row.IsSelected = false;
        }

        StatusMessage = $"Master label {pending.LabelIndex} added.";
        StatusTone = Enum_MasterLabelStatus.Guidance;
        RefreshCounts();

        await Task.CompletedTask;
    }

    [RelayCommand]
    private void RemovePendingLabel(Model_MasterLabelPendingViewModel pendingLabel)
    {
        if (pendingLabel is null)
        {
            return;
        }

        if (!PendingLabels.Remove(pendingLabel))
        {
            return;
        }

        foreach (var sourceRow in pendingLabel.Rows)
        {
            var rowViewModel = SourceRows.FirstOrDefault(candidate =>
                candidate.SourceRow.SourceRowId == sourceRow.SourceRowId
            );
            if (rowViewModel is not null)
            {
                rowViewModel.IsAssigned = false;
            }
        }

        StatusMessage = "Master label removed. Its rows are available again.";
        StatusTone = Enum_MasterLabelStatus.Guidance;
        RefreshCounts();
    }

    [RelayCommand]
    private async Task SaveAndPrintAsync()
    {
        if (IsSaving || PendingLabels.Count == 0)
        {
            return;
        }

        IsSaving = true;
        StatusMessage = "Saving master labels...";
        StatusTone = Enum_MasterLabelStatus.Working;
        try
        {
            var labels = PendingLabels.Select(BuildLabel).ToList();
            var saveResult = await _masterLabelData.SaveAsync(Module, labels);

            if (!saveResult.IsSuccess)
            {
                StatusMessage = $"Saving master labels failed: {saveResult.ErrorMessage}";
                StatusTone = Enum_MasterLabelStatus.Failure;
                if (Growl.HasHost())
                {
                    Growl.ShowError(StatusMessage);
                }
                return;
            }

            // The rows are written. Clearing the cards keeps a second press from saving the same
            // master labels twice; rows stay assigned so they cannot be reselected either.
            PendingLabels.Clear();
            RefreshCounts();

            if (string.IsNullOrWhiteSpace(MasterLabelPath))
            {
                StatusMessage = $"Saved {labels.Count} master label(s). The master label file is not configured.";
                StatusTone = Enum_MasterLabelStatus.Warning;
                CloseButtonText = "Close";
                ShowLabelPathPrompt();
                return;
            }

            var launchResult = await _labelViewLauncher.LaunchOrFocusLabelAsync(MasterLabelPath);
            if (!launchResult.IsSuccess)
            {
                StatusMessage =
                    $"Master labels saved, but opening the label file failed: {launchResult.ErrorMessage}";
                StatusTone = Enum_MasterLabelStatus.Warning;
                if (Growl.HasHost())
                {
                    Growl.ShowError(StatusMessage);
                }
                return;
            }

            StatusMessage = $"Saved {labels.Count} master label(s) and opened the label file.";
            StatusTone = Enum_MasterLabelStatus.Success;
            CloseButtonText = "Close";
            if (Growl.HasHost())
            {
                Growl.ShowSuccess(StatusMessage);
            }
        }
        finally
        {
            IsSaving = false;
        }
    }

    /// <summary>
    /// True once the operator asked, from the warning toast, to set the master label file up. The
    /// calling module reads it after the dialog closes and opens its own label path settings page,
    /// because that page belongs to the module, not to this shared dialog.
    /// </summary>
    [ObservableProperty]
    private bool _wantsLabelPathSettings;

    /// <summary>
    /// Shows the warning toast for a missing master label file with a button that asks for the
    /// settings page. The card's own close button stays available.
    /// </summary>
    private void ShowLabelPathPrompt()
    {
        if (!Growl.HasHost())
        {
            return;
        }

        var configureButton = new Button
        {
            Content = "Set up the master label file",
            Command = RequestLabelPathSettingsCommand,
        };

        Growl.Show(
            new GrowlOptions
            {
                Severity = GrowlCardSeverity.Warning,
                Title = "Master label file is not configured",
                Message = StatusMessage,
                ActionContent = configureButton,
            }
        );
    }

    [RelayCommand]
    private void RequestLabelPathSettings()
    {
        WantsLabelPathSettings = true;
        StatusMessage = "Close this window and the label path settings will open.";
        StatusTone = Enum_MasterLabelStatus.Guidance;
    }

    private Model_MasterLabel BuildLabel(Model_MasterLabelPendingViewModel pending)
    {
        return new Model_MasterLabel
        {
            Module = pending.Module,
            OperatorEmployeeNumber = pending.OperatorEmployeeNumber,
            OperatorName = pending.OperatorName,
            WorkDate = pending.WorkDate,
            PoNumber = pending.PoNumber,
            PartId = pending.PartId,
            Location = pending.Location,
            PieceQuantity = pending.PieceQuantity,
            SourceRowCount = pending.SourceRowCount,
            LotNumbers = Helper_MasterLabelPayload.BuildLotNumbers(pending.Rows),
            RowData = Helper_MasterLabelPayload.BuildRowData(pending.Rows),
            LabelIndex = pending.LabelIndex,
            CreatedBy = pending.OperatorName,
        };
    }

    private static IReadOnlyList<string> BuildDifferingFields(
        IEnumerable<Model_MasterLabelSourceRowViewModel> selectedRows
    )
    {
        var rows = selectedRows.Select(row => row.SourceRow).ToList();
        var first = rows[0];
        var differingFields = new List<string>();

        if (rows.Any(row => row.PoNumber != first.PoNumber))
        {
            differingFields.Add("PO number");
        }

        if (rows.Any(row => row.PartId != first.PartId))
        {
            differingFields.Add("part number");
        }

        if (rows.Any(row => row.Location != first.Location))
        {
            differingFields.Add("location");
        }

        if (rows.Any(row => row.WorkDate != first.WorkDate))
        {
            differingFields.Add("work date");
        }

        if (rows.Any(row => row.OperatorEmployeeNumber != first.OperatorEmployeeNumber))
        {
            differingFields.Add("operator");
        }

        return differingFields;
    }

    private void RefreshCounts()
    {
        UnassignedCount = SourceRows.Count(row => !row.IsAssigned);
        SelectedCount = SourceRows.Count(row => row.IsSelected && !row.IsAssigned);
        PendingCount = PendingLabels.Count;
        HasNoVisibleRows = SourceRows.Count == 0;
        HasVisibleRows = !HasNoVisibleRows;
    }

    /// <summary>
    /// Starts on the span the dialog was handed, so nothing the caller pre-filled is hidden. With no
    /// rows handed over — the usual case just after the label data was cleared — it starts on today
    /// so the archive is one press away instead of unreachable.
    /// </summary>
    private void ApplyDefaultDateRange()
    {
        if (_allRows.Count == 0)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            FilterFrom = new DateTimeOffset(today.ToDateTime(TimeOnly.MinValue));
            FilterTo = FilterFrom;
            return;
        }

        var oldest = _allRows.Min(row => row.SourceRow.WorkDate);
        var newest = _allRows.Max(row => row.SourceRow.WorkDate);
        FilterFrom = new DateTimeOffset(oldest.ToDateTime(TimeOnly.MinValue));
        FilterTo = new DateTimeOffset(newest.ToDateTime(TimeOnly.MinValue));
    }

    private void ApplyFilter()
    {
        var part = (FilterPart ?? string.Empty).Trim();
        var from = FilterFrom is { } start ? DateOnly.FromDateTime(start.Date) : (DateOnly?)null;
        var to = FilterTo is { } end ? DateOnly.FromDateTime(end.Date) : (DateOnly?)null;

        RefreshPartSuggestions(part);

        var matching = _allRows.Where(row =>
        {
            var source = row.SourceRow;

            if (
                part.Length > 0
                && !source.PartId.Contains(part, StringComparison.OrdinalIgnoreCase)
            )
            {
                return false;
            }

            if (from is { } lower && source.WorkDate < lower)
            {
                return false;
            }

            return to is not { } upper || source.WorkDate <= upper;
        });

        // A rebuild replaces the collection instance: the list stays small and the grid redraws once.
        SourceRows = new ObservableCollection<Model_MasterLabelSourceRowViewModel>(matching);
        RefreshCounts();
    }

    /// <summary>
    /// Rebuilds the suggestion list for what has been typed so far, newest rows first because the
    /// rows are already ordered that way.
    /// </summary>
    private void RefreshPartSuggestions(string typedPart)
    {
        var matches = _allRows
            .Select(row => row.SourceRow.PartId)
            .Concat(_rangePartSuggestions)
            .Where(partId => !string.IsNullOrWhiteSpace(partId))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(partId =>
                typedPart.Length == 0
                || partId.Contains(typedPart, StringComparison.OrdinalIgnoreCase)
            )
            .Take(20);

        PartSuggestions = new ObservableCollection<string>(matches);
    }

    [RelayCommand]
    private void ClearFilter()
    {
        FilterPart = string.Empty;
        ApplyDefaultDateRange();
        ApplyFilter();
    }

    /// <summary>
    /// Pulls archived rows for the selected range and narrows by the part box, so a label can be
    /// built from earlier work without leaving the dialog. Rows already listed are kept once.
    /// </summary>
    [RelayCommand]
    private async Task LoadRowsAsync()
    {
        if (_historyLoader is null)
        {
            return;
        }

        if (FilterFrom is not { } from || FilterTo is not { } to)
        {
            StatusMessage = "Choose both dates before loading earlier rows.";
            StatusTone = Enum_MasterLabelStatus.Warning;
            return;
        }

        if (to.Date < from.Date)
        {
            StatusMessage = "The end date must be on or after the start date.";
            StatusTone = Enum_MasterLabelStatus.Warning;
            return;
        }

        try
        {
            var loaded = await _historyLoader(
                DateOnly.FromDateTime(from.Date),
                DateOnly.FromDateTime(to.Date),
                string.IsNullOrWhiteSpace(FilterPart) ? null : FilterPart.Trim()
            );

            var added = MergeRows(loaded);
            ApplyFilter();

            StatusMessage =
                added == 0
                    ? "No earlier rows matched that range and part."
                    : $"Loaded {added} earlier row(s).";
            StatusTone =
                added == 0 ? Enum_MasterLabelStatus.Warning : Enum_MasterLabelStatus.Guidance;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not load earlier rows: {ex.Message}";
            StatusTone = Enum_MasterLabelStatus.Failure;
        }
    }

    private int MergeRows(IReadOnlyList<Model_MasterLabelSourceRow>? rows)
    {
        if (rows is null || rows.Count == 0)
        {
            return 0;
        }

        var known = _allRows
            .Select(row => row.SourceRow.SourceRowId)
            .ToHashSet(StringComparer.Ordinal);
        var added = 0;

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.SourceRowId) || !known.Add(row.SourceRowId))
            {
                continue;
            }

            var viewModel = new Model_MasterLabelSourceRowViewModel(row);
            viewModel.PropertyChanged += OnSourceRowPropertyChanged;
            _allRows.Add(viewModel);
            added++;
        }

        return added;
    }

    partial void OnFilterPartChanged(string value) => ApplyFilter();

    partial void OnFilterFromChanged(DateTimeOffset? value) => ApplyFilter();

    partial void OnFilterToChanged(DateTimeOffset? value) => ApplyFilter();

    private void OnSourceRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            e.PropertyName
            is nameof(Model_MasterLabelSourceRowViewModel.IsSelected)
                or nameof(Model_MasterLabelSourceRowViewModel.IsAssigned)
        )
        {
            RefreshCounts();
        }
    }

    private void DetachSourceRows()
    {
        foreach (var row in _allRows)
        {
            row.PropertyChanged -= OnSourceRowPropertyChanged;
        }
    }
}
