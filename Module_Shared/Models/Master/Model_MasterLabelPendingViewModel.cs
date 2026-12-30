using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Shared.Models.Master;

/// <summary>
/// One unsaved master label shown as a card. It carries only the human-readable lot list; the
/// pipe-separated lot string, the newline row text and the newline line text exist only for the saved
/// row and the printed label, never here.
/// </summary>
/// <remarks>
/// A master label may cover rows with different PO numbers, part numbers, locations, dates and
/// operators. The card reports every distinct value the label covers and the totals of all its rows.
/// </remarks>
public class Model_MasterLabelPendingViewModel
{
    public Model_MasterLabelPendingViewModel(
        string module,
        int operatorEmployeeNumber,
        string operatorName,
        DateOnly workDate,
        IReadOnlyList<Model_MasterLabelSourceRow> rows,
        int labelIndex,
        IRelayCommand<Model_MasterLabelPendingViewModel> removeCommand
    )
    {
        Module = module;
        OperatorEmployeeNumber = operatorEmployeeNumber;
        OperatorName = operatorName;
        WorkDate = workDate;
        Rows = rows;
        RemoveCommand = removeCommand;
        LabelIndex = labelIndex;

        Lines = Helper_MasterLabelLines.Group(rows);
        PartId = Helper_MasterLabelLines.JoinDistinct(rows.Select(row => row.PartId));
        PoNumber = Helper_MasterLabelLines.JoinDistinct(rows.Select(row => row.PoNumber));
        Location = Helper_MasterLabelLines.JoinDistinct(rows.Select(row => row.Location));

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

    /// <summary>The distinct part numbers the label covers, joined with a comma and a space.</summary>
    public string PartId { get; }

    /// <summary>The distinct PO numbers the label covers, joined with a comma and a space.</summary>
    public string PoNumber { get; }

    /// <summary>The distinct source-row locations the label covers, joined with a comma and a space.</summary>
    public string Location { get; }

    /// <summary>The printed part / quantity / PO lines, in first-seen order.</summary>
    public IReadOnlyList<Model_MasterLabelLine> Lines { get; }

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

    public string PartsDisplay => $"Parts: {PartId}";

    public string PoNumbersDisplay => $"POs: {PoNumber}";

    public bool HasPoNumbers => PoNumber.Length > 0;
}
