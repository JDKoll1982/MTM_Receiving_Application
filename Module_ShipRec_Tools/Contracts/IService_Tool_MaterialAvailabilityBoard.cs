using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;

/// <summary>
/// Contract for the location and part-based material availability board.
/// </summary>
public interface IService_Tool_MaterialAvailabilityBoard
{
    Task<Model_Dao_Result<List<Model_Tool_MaterialAvailabilityCard>>> GetBoardByLocationAsync(
        string locationId,
        string warehouseCode,
        int? incomingWindowDays
    );

    Task<Model_Dao_Result<List<Model_Tool_MaterialAvailabilityCard>>> GetBoardByPartAsync(
        string partId,
        string warehouseCode,
        int? incomingWindowDays
    );

    /// <summary>
    /// Builds the transaction sheet as one HTML document the browser can print, with the skids and packages
    /// received for the given dates.
    /// </summary>
    /// <param name="cards">The parts on the board.</param>
    /// <param name="locationId">The location the sheet is for.</param>
    /// <param name="receiptStartDate">The first receipt date the counts cover.</param>
    /// <param name="receiptEndDate">The last receipt date the counts cover.</param>
    /// <returns>The document, ready for a browser.</returns>
    Task<Model_Dao_Result<string>> BuildTransactionSheetHtmlAsync(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string locationId,
        DateTime? receiptStartDate = null,
        DateTime? receiptEndDate = null
    );

    /// <summary>
    /// Counts receiving label rows (one per skid or package) per part for an inclusive receipt date range.
    /// </summary>
    /// <param name="startDate">The first receipt date to count.</param>
    /// <param name="endDate">The last receipt date to count.</param>
    /// <returns>Counts keyed by part id, or the read failure.</returns>
    Task<Model_Dao_Result<Dictionary<string, int>>> GetReceivedLabelCountsAsync(
        DateTime startDate,
        DateTime endDate
    );

    Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> FuzzySearchPartsAsync(string term);

    Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> FuzzySearchLocationsAsync(
        string term,
        string warehouseCode
    );

    Task<Model_Dao_Result<bool>> PartExistsAsync(string partId);

    Task<Model_Dao_Result<bool>> LocationExistsAsync(string locationId, string warehouseCode);
}
