using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Contracts;
/// <summary>
/// Service for saving receiving load data to MySQL database.
/// </summary>
public interface IService_MySQL_Receiving
{
    /// <summary>
    /// Saves a batch of receipt rows to the label queue within one transaction. A row counts as saved
    /// only when the queue confirms exactly one inserted row; a duplicate is classified against the
    /// stored row as a verified replay or a conflict naming the load identifier, and a resolved lot
    /// marking stores in the same transaction as its queue row.
    /// </summary>
    /// <param name="loads">List of receiving loads to save</param>
    /// <returns>
    /// The per-load outcome: inserted, replayed, conflicted and unmarked load identifiers reported
    /// separately, with a safe failure description when the save did not succeed.
    /// </returns>
    public Task<Model_ReceivingReceiptSaveResult> SaveReceivingLoadsAsync(List<Model_ReceivingLoad> loads);

    /// <summary>
    /// Reconciles the rows an uncertain save submitted with the receipts already stored in the label
    /// queue, so a retry never submits a row that was already stored. A stored row with identical
    /// values is reported as a replay, a stored row with different values as a conflict naming the
    /// load identifier, and a row missing from every list was never stored.
    /// </summary>
    /// <param name="submittedLoads">The rows the save whose outcome was uncertain submitted</param>
    /// <returns>The reconciled outcome, marked uncertain when the stored receipts could not be read</returns>
    public Task<Model_ReceivingReceiptSaveResult> ReconcileReceiptsAsync(
        IReadOnlyList<Model_ReceivingLoad> submittedLoads
    );

    /// <summary>
    /// Applies one Edit Mode save as a single transaction: every staged deletion and every changed row
    /// commits together, or nothing is committed. A column the caller does not mark changed keeps its
    /// stored value, and a row with no recorded identity fails rather than sharing one.
    /// </summary>
    /// <param name="dataSource">
    /// The edit source: <see cref="Enum_DataSourceType.CurrentLabels"/> writes the label queue and
    /// <see cref="Enum_DataSourceType.History"/> writes receiving history.
    /// </param>
    /// <param name="changedRows">The rows whose fields differ from what was loaded</param>
    /// <param name="changedFieldsByKey">
    /// The differing field names for each changed row, keyed by its persisted identity
    /// (<c>history:{id}</c>, <c>queue:{id}</c> or <c>load:{guid}</c>).
    /// </param>
    /// <param name="deletedRows">The rows staged for deletion</param>
    /// <returns>
    /// The exact confirmed update and deletion counts, both zero when any statement fails and the
    /// whole batch rolls back.
    /// </returns>
    public Task<Model_Dao_Result<Model_ReceivingEditBatchResult>> ApplyEditBatchAsync(
        Enum_DataSourceType dataSource,
        IReadOnlyList<Model_ReceivingLoad> changedRows,
        IReadOnlyDictionary<string, IReadOnlyList<string>> changedFieldsByKey,
        IReadOnlyList<Model_ReceivingLoad> deletedRows
    );

    /// <summary>
    /// Retrieves receiving history for a specific part (for reference/audit).
    /// </summary>
    /// <param name="partID">Part identifier</param>
    /// <param name="startDate">Start date for history</param>
    /// <param name="endDate">End date for history</param>
    /// <returns>List of historical receiving loads</returns>
    public Task<List<Model_ReceivingLoad>> GetReceivingHistoryAsync(
        string partID,
        DateTime startDate,
        DateTime endDate
    );

    /// <summary>
    /// Retrieves the per-part average weight/quantity of one completed load/skid, combining
    /// archived history with rows still in the active label queue.
    /// </summary>
    public Task<Model_Dao_Result<List<Model_ReceivingPackageAverage>>> GetPartPackageAveragesAsync();

    /// <summary>
    /// Retrieves all receiving loads within a date range.
    /// </summary>
    /// <param name="startDate">Start date for retrieval</param>
    /// <param name="endDate">End date for retrieval</param>
    /// <returns>DAO result containing list of receiving loads</returns>
    public Task<Model_Dao_Result<List<Model_ReceivingLoad>>> GetAllReceivingLoadsAsync(
        DateTime startDate,
        DateTime endDate
    );

    /// <summary>
    /// Updates a batch of receiving loads in the database.
    /// </summary>
    /// <param name="loads">List of loads to update</param>
    /// <returns>Number of loads successfully updated</returns>
    public Task<int> UpdateReceivingLoadsAsync(List<Model_ReceivingLoad> loads);

    /// <summary>
    /// Deletes a batch of receiving loads from the database.
    /// </summary>
    /// <param name="loads">List of loads to delete</param>
    /// <returns>Number of loads successfully deleted</returns>
    public Task<int> DeleteReceivingLoadsAsync(List<Model_ReceivingLoad> loads);

    /// <summary>
    /// Performs one bounded real connection check against the MySQL database.
    /// </summary>
    /// <returns>True only when the database answers; false with a logged error when it does not</returns>
    public Task<bool> TestConnectionAsync();

    /// <summary>
    /// Moves active label queue rows to history and clears the queue.
    /// </summary>
    /// <param name="archivedBy">User performing the archive action</param>
    /// <param name="employeeNumber"></param>
    /// <param name="clearAllRows"></param>
    /// <returns>DAO result containing number of rows moved</returns>
    public Task<Model_Dao_Result<int>> ClearLabelDataToHistoryAsync(
        string archivedBy,
        int employeeNumber,
        bool clearAllRows
    );

    /// <summary>
    /// Retrieves all rows from the active label queue (receiving_label_data).
    /// Used by Edit Mode "Current Labels" to load today's pending labels.
    /// </summary>
    /// <returns>DAO result containing list of current label loads</returns>
    public Task<Model_Dao_Result<List<Model_ReceivingLoad>>> GetCurrentLabelDataAsync();

    /// <summary>
    /// The part numbers that still receive a lot code, read from the lot-marking tool's enabled list.
    /// A part the list does not name prints without its lot code, even when the saved row still carries the
    /// shape and colour it was given while it was marked.
    /// </summary>
    /// <returns>The enabled part numbers, compared without regard to case.</returns>
    public Task<Model_Dao_Result<IReadOnlySet<string>>> GetLotMarkingEnabledPartsAsync();

    /// <summary>
    /// The part numbers on the welded-coil list, read from the list Extra Tools, Welded Coils maintains.
    /// A part the list names prints the weld graphic on its receiving tag so the coil is welded before it
    /// goes on the press cradle.
    /// </summary>
    /// <returns>The welded part numbers, compared without regard to case.</returns>
    public Task<Model_Dao_Result<IReadOnlySet<string>>> GetWeldedCoilPartsAsync();

    /// <summary>
    /// Checks whether the active receiving label queue currently contains any rows.
    /// </summary>
    public Task<bool> HasActiveLabelDataAsync();

    /// <summary>
    /// Deletes rows from the active receiving_label_data print queue.
    /// Used by Edit Mode when rows are removed from Current Labels.
    /// </summary>
    /// <param name="loads">The list of receiving loads to delete.</param>
    public Task<int> DeleteCurrentLabelDataAsync(List<Model_ReceivingLoad> loads);

    /// <summary>
    /// Updates rows in the active receiving_label_data print queue.
    /// Used by Edit Mode when saving edits to Current Labels records.
    /// </summary>
    /// <param name="loads">The list of receiving loads to update.</param>
    public Task<int> UpdateCurrentLabelDataAsync(List<Model_ReceivingLoad> loads);

    /// <summary>
    /// Copies a single row from receiving_history back into receiving_label_data
    /// so it can be re-printed. Sets is_reprint = 1 on the queued row.
    /// </summary>
    /// <param name="historyId">The receiving_history.id of the row to requeue.</param>
    public Task<Model_Dao_Result<int>> InsertFromHistoryAsync(int historyId);

    /// <summary>
    /// Loads receiving history rows for the Reprint Labels page, including whether each row
    /// is already queued for reprint.
    /// </summary>
    public Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> GetReprintHistoryAsync(
        Model_ReprintHistoryFilter filter
    );

    /// <summary>
    /// Returns all reusable non-PO reference entries for Receiving.
    /// </summary>
    public Task<Model_Dao_Result<List<Model_ReceivingNonPOEntry>>> GetNonPOEntriesAsync();

    /// <summary>
    /// Saves or increments a reusable non-PO reference entry for Receiving.
    /// </summary>
    /// <param name="value"></param>
    /// <param name="createdBy"></param>
    public Task<Model_Dao_Result> SaveNonPOEntryAsync(string value, string createdBy);

    /// <summary>
    /// Deletes a reusable non-PO reference entry for Receiving.
    /// </summary>
    /// <param name="id"></param>
    public Task<Model_Dao_Result> DeleteNonPOEntryAsync(int id);

    /// <summary>
    /// Returns the saved per-part default non-PO reference for a Receiving part.
    /// </summary>
    /// <param name="partId"></param>
    public Task<Model_Dao_Result<string?>> GetNonPOPartDefaultAsync(string partId);

    /// <summary>
    /// Saves the per-part default non-PO reference for a Receiving part.
    /// </summary>
    /// <param name="partId"></param>
    /// <param name="value"></param>
    /// <param name="updatedBy"></param>
    public Task<Model_Dao_Result> SaveNonPOPartDefaultAsync(
        string partId,
        string value,
        string updatedBy
    );

    /// <summary>
    /// Reads receiving history for the shared master label dialog.
    /// </summary>
    /// <param name="from">First day to include.</param>
    /// <param name="to">Last day to include.</param>
    /// <param name="partId">Part number to narrow to, or null for every part.</param>
    /// <returns>The matching rows, or the failure that stopped the read.</returns>
    public Task<Model_Dao_Result<List<Model_MasterLabelSourceRow>>> GetMasterLabelHistoryAsync(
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
    public Task<Model_Dao_Result<List<string>>> GetMasterLabelPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    );
}
