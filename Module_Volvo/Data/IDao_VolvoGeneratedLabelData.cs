using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Volvo.Models;

namespace MTM_Receiving_Application.Module_Volvo.Data;

/// <summary>
/// Abstraction over the active/history Volvo generated-label queue.
/// </summary>
public interface IDao_VolvoGeneratedLabelData
{
    Task<Model_Dao_Result<int>> ReplaceForShipmentAsync(
        int shipmentId,
        List<Model_VolvoGeneratedLabelData> rows
    );

    Task<Model_Dao_Result<List<Model_VolvoGeneratedLabelData>>> GetActiveLabelDataAsync();

    /// <summary>
    /// Reads archived generated label rows for the shared master label dialog.
    /// </summary>
    /// <param name="from">First day to include.</param>
    /// <param name="to">Last day to include.</param>
    /// <param name="partId">Part number to narrow to, or null for every part.</param>
    /// <returns>The matching rows, or the failure that stopped the read.</returns>
    Task<Model_Dao_Result<List<Model_MasterLabelSourceRow>>> GetMasterLabelHistoryAsync(
        DateOnly from,
        DateOnly to,
        string? partId
    );

    /// <summary>
    /// Lists the distinct part numbers held by the live queue and the archive for a date range.
    /// </summary>
    /// <param name="from">First day to include.</param>
    /// <param name="to">Last day to include.</param>
    /// <returns>The distinct part numbers, or the failure that stopped the read.</returns>
    Task<Model_Dao_Result<List<string>>> GetMasterLabelPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    );

    Task<Model_Dao_Result<int>> DeleteByShipmentAsync(int shipmentId);

    Task<Model_Dao_Result<int>> ClearToHistoryAsync(
        string archivedBy,
        int employeeNumber,
        bool clearAllRows
    );

    Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> GetReprintHistoryAsync(
        Model_ReprintHistoryFilter filter
    );

    Task<Model_Dao_Result<int>> InsertFromHistoryAsync(
        int historyId,
        string queuedBy,
        int employeeNumber
    );
}
