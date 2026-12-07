using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DevWinUI;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Shared.Models.Master;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// Owns every decision behind the shared master label dialog: which rows may be selected, how a
/// pending label is built, and how one Save &amp; Print writes the queue before launching LabelView.
/// </summary>
public partial class ViewModel_Shared_MasterLabelDialog : ObservableObject
{
    private readonly IService_MasterLabelData _masterLabelData;
    private readonly IService_LabelViewLauncher _labelViewLauncher;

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

    [ObservableProperty]
    private ObservableCollection<Model_MasterLabelPendingViewModel> _pendingLabels = new();

    [ObservableProperty]
    private int _unassignedCount;

    [ObservableProperty]
    private int _pendingCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSaveAndPrint))]
    private bool _isSaving;

    /// <summary>False while a save is in flight, so the button cannot start a second one.</summary>
    public bool CanSaveAndPrint => !IsSaving;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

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

    public Task InitializeAsync(
        string module,
        int operatorEmployeeNumber,
        string operatorName,
        IReadOnlyList<Model_MasterLabelSourceRow> rows,
        string masterLabelPath
    )
    {
        Module = module;
        OperatorEmployeeNumber = operatorEmployeeNumber;
        OperatorName = operatorName;
        MasterLabelPath = masterLabelPath ?? string.Empty;
        StatusMessage = string.Empty;
        IsSaving = false;

        SourceRows = new ObservableCollection<Model_MasterLabelSourceRowViewModel>(
            (rows ?? Array.Empty<Model_MasterLabelSourceRow>()).Select(
                row => new Model_MasterLabelSourceRowViewModel(row)
            )
        );
        PendingLabels = new ObservableCollection<Model_MasterLabelPendingViewModel>();
        _nextLabelIndex = 1;

        RefreshCounts();
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task AddMasterLabelAsync()
    {
        var selected = SourceRows.Where(row => row.IsSelected && !row.IsAssigned).ToList();

        if (selected.Count == 0)
        {
            StatusMessage = "Select at least one row to add a master label.";
            return;
        }

        var differingFields = BuildDifferingFields(selected);
        if (differingFields.Count > 0)
        {
            StatusMessage =
                "Selected rows must share the same PO number, part number, location, work date and operator. "
                + $"Differing fields: {string.Join(", ", differingFields)}.";
            return;
        }

        var sourceRows = selected.ConvertAll(row => row.SourceRow);
        var pieceQuantity = sourceRows.Sum(row => row.WeightQuantity);
        if (pieceQuantity <= 0)
        {
            StatusMessage = "The selected rows have no positive quantity to print.";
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
        try
        {
            var labels = PendingLabels.Select(BuildLabel).ToList();
            var saveResult = await _masterLabelData.SaveAsync(Module, labels);

            if (!saveResult.IsSuccess)
            {
                StatusMessage = $"Saving master labels failed: {saveResult.ErrorMessage}";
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
                if (Growl.HasHost())
                {
                    Growl.ShowWarning(StatusMessage);
                }
                return;
            }

            var launchResult = await _labelViewLauncher.LaunchLabelAsync(MasterLabelPath);
            if (!launchResult.IsSuccess)
            {
                StatusMessage =
                    $"Master labels saved, but opening the label file failed: {launchResult.ErrorMessage}";
                if (Growl.HasHost())
                {
                    Growl.ShowError(StatusMessage);
                }
                return;
            }

            StatusMessage = $"Saved {labels.Count} master label(s) and opened the label file.";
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
        PendingCount = PendingLabels.Count;
    }
}
