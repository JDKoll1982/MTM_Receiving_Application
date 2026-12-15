using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Shared.Models.Master;

/// <summary>
/// One unsaved master label shown as a card. It carries only the human-readable lot list; the
/// pipe-separated lot string and the newline row text exist only for LabelView and are built at
/// save time, never here.
/// </summary>
public class Model_MasterLabelPendingViewModel
{
    public Model_MasterLabelPendingViewModel(
        string module,
        int operatorEmployeeNumber,
        string operatorName,
        DateOnly workDate,
        string poNumber,
        string partId,
        string location,
        IReadOnlyList<Model_MasterLabelSourceRow> rows,
        int labelIndex,
        IRelayCommand<Model_MasterLabelPendingViewModel> removeCommand
    )
    {
        Module = module;
        OperatorEmployeeNumber = operatorEmployeeNumber;
        OperatorName = operatorName;
        WorkDate = workDate;
        PoNumber = poNumber;
        PartId = partId;
        Location = location;
        Rows = rows;
        LabelIndex = labelIndex;
        RemoveCommand = removeCommand;

        SourceRowCount = rows.Count;
        PieceQuantity = rows.Sum(row => row.WeightQuantity);
        PackageSummary = Helper_MasterLabelPackageSummary.Build(rows);
        LotNumbersDisplay = string.Join(
            ", ",
            rows.Select(row => Helper_MasterLabelPayload.Clean(row.HeatLotNumber))
        );
    }

    public string Module { get; }

    public int OperatorEmployeeNumber { get; }

    public string OperatorName { get; }

    public DateOnly WorkDate { get; }

    public string PoNumber { get; }

    public string PartId { get; }

    public string Location { get; }

    public IReadOnlyList<Model_MasterLabelSourceRow> Rows { get; }

    public int SourceRowCount { get; }

    public decimal PieceQuantity { get; }

    public string PackageSummary { get; }

    public string LotNumbersDisplay { get; }

    public int LabelIndex { get; }

    public IRelayCommand<Model_MasterLabelPendingViewModel> RemoveCommand { get; }

    public string LabelTitle => $"Master Label {LabelIndex}";

    public string RowCountDisplay => SourceRowCount == 1 ? "1 row" : $"{SourceRowCount} rows";

    public string PieceQuantityDisplay =>
        $"{Helper_MasterLabelPayload.FormatQuantityForDisplay(PieceQuantity)} pcs";
}
