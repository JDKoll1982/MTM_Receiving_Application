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
    /// Builds the transaction sheet as a document the shared preview can show, with the skids and packages
    /// received for the given dates.
    /// </summary>
    /// <param name="cards">The parts on the board.</param>
    /// <param name="locationId">The location the sheet is for.</param>
    /// <param name="receiptStartDate">The first receipt date the counts cover.</param>
    /// <param name="receiptEndDate">The last receipt date the counts cover.</param>
    /// <returns>The document, ready for the preview.</returns>
    Task<Model_Dao_Result<Model_PrintDocument>> FormatTransactionSheetForPrintAsync(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string locationId,
        DateTime? receiptStartDate = null,
        DateTime? receiptEndDate = null
    );

    Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> FuzzySearchPartsAsync(string term);

    Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> FuzzySearchLocationsAsync(
        string term,
        string warehouseCode
    );

    Task<Model_Dao_Result<bool>> PartExistsAsync(string partId);

    Task<Model_Dao_Result<bool>> LocationExistsAsync(string locationId, string warehouseCode);
}
