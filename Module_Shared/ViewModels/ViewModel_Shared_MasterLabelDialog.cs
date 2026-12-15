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
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Master;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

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
    private readonly IService_SharedPrintPreviewLauncher? _printPreviewLauncher;

    /// <summary>
    /// Set by the view so a print can be parented to the window the dialog sits in.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>The window a print is parented to, or zero when the view has not set one.</summary>
    private IntPtr OwnerWindowHandle() => GetWindowHandle?.Invoke() ?? IntPtr.Zero;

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

    /// <summary>
    /// Reads the welded-coil list, or null when the calling module has no access to it. Null prints the
    /// company logo on every master label, which is what a module that works in dunnage rather than coils
    /// wants.
    /// </summary>
    private Func<Task<IReadOnlySet<string>?>>? _weldedPartsLoader;

    private IReadOnlyList<string> _rangePartSuggestions = Array.Empty<string>();

    [ObservableProperty]
    public partial string Module { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int OperatorEmployeeNumber { get; set; }

    [ObservableProperty]
    public partial string OperatorName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MasterLabelPath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ObservableCollection<Model_MasterLabelSourceRowViewModel> SourceRows { get; set; } = new();

    /// <summary>
    /// Every row the dialog was given. <see cref="SourceRows"/> is the filtered view of this, so a
    /// filter change never has to go back to the database.
    /// </summary>
    private readonly List<Model_MasterLabelSourceRowViewModel> _allRows = new();

    [ObservableProperty]
    public partial string FilterPart { get; set; } = string.Empty;

    /// <summary>
    /// Part numbers the search box offers while the operator types, drawn from the rows already
    /// loaded so the suggestion list can never name a part with nothing behind it.
    /// </summary>
    [ObservableProperty]
    public partial ObservableCollection<string> PartSuggestions { get; set; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateRangeText))]
    public partial DateTimeOffset? FilterFrom { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateRangeText))]
    public partial DateTimeOffset? FilterTo { get; set; }

    /// <summary>
    /// The range the list is showing, written on the button that opens the shared date flyout: both ends
    /// when they are known, otherwise the words that say the list is not narrowed by date.
    /// </summary>
    public string DateRangeText =>
        FilterFrom is { } from && FilterTo is { } to
            ? $"{from.Date:MM/dd/yyyy} - {to.Date:MM/dd/yyyy}"
            : "Any date";

    [ObservableProperty]
    public partial ObservableCollection<Model_MasterLabelPendingViewModel> PendingLabels { get; set; } = new();

    [ObservableProperty]
    public partial int UnassignedCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPendingLabels))]
    [NotifyPropertyChangedFor(nameof(HasNoPendingLabels))]
    [NotifyPropertyChangedFor(nameof(CanSaveAndPrint))]
    public partial int PendingCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAddMasterLabel))]
    public partial int SelectedCount { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSaveAndPrint))]
    [NotifyPropertyChangedFor(nameof(CanAddMasterLabel))]
    public partial bool IsSaving { get; set; }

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
    public partial bool HasVisibleRows { get; set; }

    /// <summary>Shows the note that says the filter matched nothing.</summary>
    [ObservableProperty]
    public partial bool HasNoVisibleRows { get; set; }

    /// <summary>True when the calling module can supply archived rows, which shows the load action.</summary>
    [ObservableProperty]
    public partial bool CanLoadHistory { get; set; }

    [ObservableProperty]
    public partial string StatusMessage { get; set; } = GuidanceText;

    [ObservableProperty]
    public partial Enum_MasterLabelStatus StatusTone { get; set; } = Enum_MasterLabelStatus.Guidance;

    /// <summary>
    /// The footer's dismiss label. It reads Cancel until something is saved, then Close, because
    /// there is nothing left to discard.
    /// </summary>
    [ObservableProperty]
    public partial string CloseButtonText { get; set; } = "Cancel";

    /// <summary>
    /// The next label index for this session. It only ever moves forward, so removing a card
    /// never lets a later add reuse an index that is already on a card.
    /// </summary>
    private int _nextLabelIndex = 1;

    public ViewModel_Shared_MasterLabelDialog(
        IService_MasterLabelData masterLabelData,
        IService_LabelViewLauncher labelViewLauncher,
        IService_SharedPrintPreviewLauncher? printPreviewLauncher = null
    )
    {
        _masterLabelData =
            masterLabelData ?? throw new ArgumentNullException(nameof(masterLabelData));
        _labelViewLauncher =
            labelViewLauncher ?? throw new ArgumentNullException(nameof(labelViewLauncher));
        _printPreviewLauncher = printPreviewLauncher;

        PrintControl = new ViewModel_Shared_PrintControl(
            PrintTypeCatalog.NormalLabelsKey,
            "Pending master labels",
            scopeCount: 0,
            labelKey: LabelCatalog.MasterKey,
            primaryLabel: "Print Master Label",
            printAction: SaveAndPrintForControlAsync,
            surfaceItems:
            (Model_PrintControlItem[])[
                new("Open the label file in LABELVIEW", LabelViewActionKey, IsPrimaryAction: false, IsFallback: true),
            ],
            surfaceAction: RunSurfaceActionAsync
        );
    }

    /// <summary>The action that keeps the LABELVIEW path offered while the native layout waits on sign-off.</summary>
    private const string LabelViewActionKey = "master-labelview";

    /// <summary>
    /// The one print control the dialog hosts. Its primary action saves the rows and then prints them on the
    /// application's own master layout; the LABELVIEW path stays offered beside it.
    /// </summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }

    /// <summary>
    /// Saves the pending labels and then prints them on the application's own master layout, in that order,
    /// which is the order the dialog always had. The rows must be written before the tags are sent, because
    /// the master label is the record of what was saved.
    /// </summary>
    /// <returns>The job's result; a real <see cref="Enum_PrintJobOutcome.Sent"/> once the launcher has had the job.</returns>
    private async Task<Model_PrintJobResult> SaveAndPrintForControlAsync()
    {
        var pageCount = PendingLabels.Count;

        var saved = await SavePendingLabelsAsync();

        if (saved is null || saved.Count == 0)
        {
            return new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome =
                    StatusTone == Enum_MasterLabelStatus.Failure
                        ? Enum_PrintJobOutcome.Failed
                        : Enum_PrintJobOutcome.Refused,
                PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
                LabelKey = LabelCatalog.MasterKey,
                Message = StatusMessage,
            };
        }

        if (_printPreviewLauncher is null)
        {
            return new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Refused,
                PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
                LabelKey = LabelCatalog.MasterKey,
                PageCount = pageCount,
                Message = "The print preview is not available in this window.",
            };
        }

        try
        {
            var weldedParts = _weldedPartsLoader is null ? null : await _weldedPartsLoader();
            var documents = saved
                .Select(label => BuildDocument(label, weldedParts))
                .ToList();
            var pages = documents.Sum(document => document.Pages?.Count ?? 0);

            // The one preview shows every saved tag in one window, so an operator printing several master
            // labels sees them together rather than one window per label.
            var request = new Model_PrintPreviewRequest(
                new Model_PrintDocument(
                    Enum_PrintDocumentKind.Label,
                    LabelCatalog.Get(LabelCatalog.MasterKey).LabelName,
                    PrintTypeCatalog.NormalLabelsKey,
                    Pages: documents.SelectMany(document => document.Pages ?? (Model_LabelLayout[])[]).ToList()
                ),
                PrintTypeCatalog.NormalLabelsKey,
                OwnerWindowHandle(),
                RetainedJob: documents.Count == 1 ? documents[0] : null
            );

            var result = await _printPreviewLauncher.ShowAsync(request);

            // The strip keeps the request, so `Print again` re-sends this job rather than saving the rows
            // a second time (FR-057).
            PrintControl.ShowResult(result, request);

            StatusTone =
                result.Outcome == Enum_PrintJobOutcome.Sent
                    ? Enum_MasterLabelStatus.Success
                    : Enum_MasterLabelStatus.Warning;
            StatusMessage = Helper_SharedPrintResultText.Describe(result);

            result.LabelKey = LabelCatalog.MasterKey;
            result.PageCount = pages;

            return result;
        }
        catch (Exception exception)
        {
            StatusMessage = $"The master labels could not be printed: {exception.Message}";
            StatusTone = Enum_MasterLabelStatus.Failure;

            return new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Failed,
                PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
                LabelKey = LabelCatalog.MasterKey,
                PageCount = pageCount,
                Message = StatusMessage,
            };
        }
    }

    /// <summary>
    /// Draws one saved master label on the application's own layout, marking a welded coil when the
    /// caller's welded-coil list names its part.
    /// </summary>
    private static Model_PrintDocument BuildDocument(
        Model_MasterLabel label,
        IReadOnlySet<string>? weldedParts
    ) =>
        new(
            Enum_PrintDocumentKind.Label,
            LabelCatalog.Get(LabelCatalog.MasterKey).LabelName,
            PrintTypeCatalog.NormalLabelsKey,
            Pages:
            (Model_LabelLayout[])[
                Label_MasterTemplate.Create(
                    new Model_MasterLabelContent
                    {
                        PartId = label.PartId,
                        PieceQuantity = label.PieceQuantity,
                        PoNumber = label.PoNumber ?? string.Empty,
                        PackageSummary = label.PackageSummary,
                        OperatorEmployeeNumber = label.OperatorEmployeeNumber,
                        WorkDate = label.WorkDate,
                        RequiresWeld =
                            weldedParts is not null
                            && weldedParts.Contains(label.PartId.Trim()),
                    }
                ),
            ]
        );

    /// <summary>Runs the dialog's own menu items.</summary>
    private async Task RunSurfaceActionAsync(string actionKey)
    {
        if (actionKey == LabelViewActionKey)
        {
            await SaveAndPrintAsync();
        }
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
        Func<DateOnly, DateOnly, Task<IReadOnlyList<string>>>? partSuggestionLoader = null,
        Func<Task<IReadOnlySet<string>?>>? weldedPartsLoader = null
    )
    {
        _historyLoader = historyLoader;
        _partSuggestionLoader = partSuggestionLoader;
        _weldedPartsLoader = weldedPartsLoader;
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
        var labels = await SavePendingLabelsAsync();

        if (labels is null || labels.Count == 0)
        {
            return;
        }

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

    /// <summary>
    /// Writes the pending labels to the master label store and clears the cards, so a second press cannot
    /// save the same labels twice.
    /// </summary>
    /// <returns>The labels that were written, or <c>null</c> when nothing was written.</returns>
    private async Task<IReadOnlyList<Model_MasterLabel>?> SavePendingLabelsAsync()
    {
        if (IsSaving || PendingLabels.Count == 0)
        {
            return null;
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
                return null;
            }

            // The rows are written. Clearing the cards keeps a second press from saving the same
            // master labels twice; rows stay assigned so they cannot be reselected either.
            PendingLabels.Clear();
            RefreshCounts();

            return labels;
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
    public partial bool WantsLabelPathSettings { get; set; }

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
            PackageSummary = pending.PackageSummary,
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
