using System;
using System.Data;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Core.Helpers.Master;

/// <summary>
/// Maps one history row onto the shared master label source row.
/// </summary>
/// <remarks>
/// The three per-module history procedures
/// (<c>sp_Receiving_History_GetForMasterLabel</c>,
/// <c>sp_Dunnage_History_GetForMasterLabel</c> and
/// <c>sp_Volvo_GeneratedLabelHistory_GetForMasterLabel</c>) deliberately return the same column
/// names, so one mapper serves all three and a module can never drift into a different shape.
/// </remarks>
public static class Helper_MasterLabelHistoryRow
{
    /// <summary>
    /// Projects a history row into the dialog's source row.
    /// </summary>
    /// <param name="row">One row of the history result set.</param>
    /// <param name="module">The module the row belongs to.</param>
    /// <returns>The source row the dialog lists.</returns>
    public static Model_MasterLabelSourceRow Map(DataRow row, string module)
    {
        ArgumentNullException.ThrowIfNull(row);

        return new Model_MasterLabelSourceRow
        {
            Module = module,
            SourceRowId = Text(row, "source_row_id"),
            LoadNumber = Text(row, "load_number"),
            WeightQuantity = Number(row, "quantity"),
            HeatLotNumber = Text(row, "heat_lot_number"),
            InitialLocation = Text(row, "initial_location"),
            Location = Text(row, "initial_location"),
            PoNumber = Text(row, "po_number"),
            PartId = Text(row, "part_id"),
            WorkDate = Date(row, "work_date"),
            OperatorEmployeeNumber = (int)Number(row, "employee_number"),
        };
    }

    private static string Text(DataRow row, string column) =>
        row[column] is null or DBNull ? string.Empty : Convert.ToString(row[column]) ?? string.Empty;

    private static decimal Number(DataRow row, string column) =>
        row[column] is null or DBNull ? 0m : Convert.ToDecimal(row[column]);

    private static DateOnly Date(DataRow row, string column) =>
        row[column] is null or DBNull
            ? DateOnly.FromDateTime(DateTime.Today)
            : DateOnly.FromDateTime(Convert.ToDateTime(row[column]));
}
