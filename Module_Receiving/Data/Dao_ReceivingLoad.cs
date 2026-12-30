using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Helpers.Database;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Module_Receiving.Data;

public class Dao_ReceivingLoad
{
    private readonly string _connectionString;
    private const string DefaultInitialLocation = "Nothing Entered";

    // Full-row callers mark every column sp_Receiving_Load_Update can write, so their behavior
    // stays what it was before the procedure accepted a changed-column set.
    private const string AllUpdateColumns =
        "PartID,PartType,PONumber,POLineNumber,LoadNumber,WeightQuantity,HeatLotNumber,"
        + "InitialLocation,PackagesPerLoad,PackageTypeName,WeightPerPackage,IsNonPOItem,ReceivedDate";

    private const string MissingIdentityMessage =
        "A row in the edit grid has no saved record number, queue number or load identifier.";

    private static readonly HashSet<string> s_updateColumnMarks = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        "PartID",
        "PartType",
        "PONumber",
        "POLineNumber",
        "LoadNumber",
        "WeightQuantity",
        "HeatLotNumber",
        "Heat",
        "InitialLocation",
        "PackagesPerLoad",
        "PackageTypeName",
        "WeightPerPackage",
        "IsNonPOItem",
        "ReceivedDate",
    };

    public Dao_ReceivingLoad(string connectionString)
    {
        _connectionString =
            connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    private static string? CleanPONumber(string? poNumber)
    {
        if (string.IsNullOrEmpty(poNumber))
        {
            return null;
        }

        return poNumber.Replace("PO-", "", StringComparison.OrdinalIgnoreCase).Trim();
    }

    private static bool IsDuplicateKeyError(Model_Dao_Result result)
    {
        if (result.Exception is MySqlException mySqlException && mySqlException.Number == 1062)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(result.ErrorMessage))
        {
            return false;
        }

        var errorMessage = result.ErrorMessage;
        return errorMessage.Contains("Duplicate entry", StringComparison.OrdinalIgnoreCase)
            && (
                errorMessage.Contains("1062", StringComparison.OrdinalIgnoreCase)
                || errorMessage.Contains("PRIMARY", StringComparison.OrdinalIgnoreCase)
            );
    }

    private static string NormalizeLocation(string? location)
    {
        return string.IsNullOrWhiteSpace(location) ? DefaultInitialLocation : location.Trim();
    }

    public async Task<Model_Dao_Result<int>> SaveLoadsAsync(List<Model_ReceivingLoad> loads)
    {
        if (loads == null || loads.Count == 0)
        {
            return Model_Dao_Result_Factory.Failure<int>("Loads list cannot be null or empty");
        }

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            int savedCount = 0;
            var savedAt = DateTime.Now;

            // Pre-compute per-part skid totals and sequences for the "N of M" label counter.
            var partTotals = loads
                .GroupBy(l => l.PartID, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
            var partSequenceCounters = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase
            );

            foreach (var load in loads)
            {
                if (!partSequenceCounters.ContainsKey(load.PartID))
                {
                    partSequenceCounters[load.PartID] = 0;
                }
                partSequenceCounters[load.PartID]++;
                int skidSequence = partSequenceCounters[load.PartID];
                int skidTotal = partTotals[load.PartID];

                var roundedQuantity = Convert.ToInt32(
                    Math.Round(load.WeightQuantity, 0, MidpointRounding.AwayFromZero)
                );
                var cleanedPoNumber = CleanPONumber(load.PoNumber);
                object poNumber = cleanedPoNumber is null ? DBNull.Value : cleanedPoNumber;
                object poVendor = string.IsNullOrWhiteSpace(load.PoVendor)
                    ? DBNull.Value
                    : load.PoVendor;
                object poStatus = string.IsNullOrWhiteSpace(load.PoStatus)
                    ? DBNull.Value
                    : load.PoStatus;
                object poDueDate = load.PoDueDate.HasValue
                    ? load.PoDueDate.Value.Date
                    : DBNull.Value;
                object userId = string.IsNullOrWhiteSpace(load.UserId) ? DBNull.Value : load.UserId;
                object vendorName = string.IsNullOrWhiteSpace(load.PoVendor)
                    ? DBNull.Value
                    : load.PoVendor;
                object qualityHoldRestrictionType = string.IsNullOrWhiteSpace(
                    load.QualityHoldRestrictionType
                )
                    ? DBNull.Value
                    : load.QualityHoldRestrictionType;
                var parameters = new Dictionary<string, object>
                {
                    { "load_id", load.LoadID.ToString() },
                    { "load_number", load.LoadNumber },
                    { "quantity", roundedQuantity },
                    { "weight_quantity", load.WeightQuantity },
                    { "part_id", load.PartID },
                    { "part_description", load.PartDescription ?? string.Empty },
                    { "part_type", load.PartType ?? string.Empty },
                    { "po_number", poNumber },
                    { "po_line_number", load.PoLineNumber ?? string.Empty },
                    { "po_vendor", poVendor },
                    { "po_status", poStatus },
                    { "po_due_date", poDueDate },
                    { "qty_ordered", load.QtyOrdered },
                    { "unit_of_measure", load.UnitOfMeasure ?? "EA" },
                    { "remaining_quantity", load.RemainingQuantity },
                    { "employee_number", load.EmployeeNumber },
                    { "user_id", userId },
                    { "heat", load.HeatLotNumber ?? string.Empty },
                    { "received_date", load.ReceivedDate },
                    { "transaction_date", load.ReceivedDate.Date },
                    { "initial_location", NormalizeLocation(load.InitialLocation) },
                    { "packages_per_load", load.PackagesPerLoad },
                    { "package_type_name", load.PackageTypeName ?? string.Empty },
                    { "weight_per_package", load.WeightPerPackage },
                    { "coils_on_skid", (object)DBNull.Value },
                    { "label_number", load.LoadNumber },
                    { "vendor_name", vendorName },
                    { "is_non_po_item", load.IsNonPOItem },
                    { "is_quality_hold_required", load.IsQualityHoldRequired },
                    { "is_quality_hold_acknowledged", load.IsQualityHoldAcknowledged },
                    { "quality_hold_restriction_type", qualityHoldRestrictionType },
                    { "part_skid_sequence", skidSequence },
                    { "part_skid_total", skidTotal },
                    { "created_at", savedAt },
                    { "heat_shape_code", DBNull.Value },
                    { "heat_color_code", DBNull.Value },
                };

                var result = await Helper_Database_StoredProcedure.ExecuteInTransactionAsync(
                    connection,
                    transaction,
                    "sp_Receiving_LabelData_InsertWithTimestamp",
                    parameters
                );

                if (!result.Success)
                {
                    if (IsDuplicateKeyError(result))
                    {
                        continue;
                    }

                    throw new InvalidOperationException(result.ErrorMessage, result.Exception);
                }

                savedCount++;
            }

            await transaction.CommitAsync();
            return Model_Dao_Result_Factory.Success<int>(savedCount);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Model_Dao_Result_Factory.Failure<int>($"Failed to save loads: {ex.Message}", ex);
        }
    }

    public async Task<Model_Dao_Result<int>> UpdateLoadsAsync(List<Model_ReceivingLoad> loads)
    {
        if (loads == null || loads.Count == 0)
        {
            return Model_Dao_Result_Factory.Failure<int>("Loads list cannot be null or empty");
        }

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            int updatedCount = 0;

            foreach (var load in loads)
            {
                if (load.LoadID == Guid.Empty && !load.HistoryRecordID.HasValue)
                {
                    throw new InvalidOperationException(
                        "Cannot update a receiving history row without a persisted identifier."
                    );
                }

                var parameters = CreateHistoryUpdateParameters(load, AllUpdateColumns);

                var result = await Helper_Database_StoredProcedure.ExecuteInTransactionAsync(
                    connection,
                    transaction,
                    "sp_Receiving_Load_Update",
                    parameters
                );

                if (!result.Success)
                {
                    throw new InvalidOperationException(result.ErrorMessage, result.Exception);
                }

                if (result.AffectedRows <= 0)
                {
                    var historyRowExists = await ReceivingHistoryRowExistsAsync(
                        connection,
                        transaction,
                        load
                    );

                    if (!historyRowExists)
                    {
                        throw new InvalidOperationException(
                            $"No receiving history row matched the update request for load '{load.LoadNumber}'."
                        );
                    }
                }

                updatedCount++;
            }

            await transaction.CommitAsync();
            return Model_Dao_Result_Factory.Success<int>(updatedCount);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Model_Dao_Result_Factory.Failure<int>(
                $"Failed to update loads: {ex.Message}",
                ex
            );
        }
    }

    private static async Task<bool> ReceivingHistoryRowExistsAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Model_ReceivingLoad load
    )
    {
        const string sql = @"
SELECT 1
FROM receiving_history
WHERE (@historyRecordId IS NOT NULL AND id = @historyRecordId)
   OR (
        @historyRecordId IS NULL
        AND @loadId IS NOT NULL
        AND @loadId <> ''
        AND load_guid = @loadId
   )
LIMIT 1;";

        object historyRecordId = CreateHistoryRecordIdParameter(load);
        object loadId = CreateLoadIdParameter(load);

        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@historyRecordId", historyRecordId);
        command.Parameters.AddWithValue("@loadId", loadId);

        var scalar = await command.ExecuteScalarAsync();
        return scalar != null && scalar != DBNull.Value;
    }

    public async Task<Model_Dao_Result<int>> DeleteLoadsAsync(List<Model_ReceivingLoad> loads)
    {
        if (loads == null || loads.Count == 0)
        {
            return Model_Dao_Result_Factory.Success<int>(0);
        }

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            int deletedCount = 0;

            foreach (var load in loads)
            {
                if (load.LoadID == Guid.Empty && !load.HistoryRecordID.HasValue)
                {
                    throw new InvalidOperationException(
                        "Cannot delete a receiving history row without a persisted identifier."
                    );
                }

                var parameters = new Dictionary<string, object>
                {
                    { "LoadID", CreateLoadIdParameter(load) },
                    { "HistoryRecordID", CreateHistoryRecordIdParameter(load) },
                };

                var result = await Helper_Database_StoredProcedure.ExecuteInTransactionAsync(
                    connection,
                    transaction,
                    "sp_Receiving_Load_Delete",
                    parameters
                );

                if (!result.Success)
                {
                    throw new InvalidOperationException(result.ErrorMessage, result.Exception);
                }

                if (result.AffectedRows <= 0)
                {
                    // sp_Receiving_Load_Delete restores FOREIGN_KEY_CHECKS as its final
                    // statement, so MySQL reports that trailing SET's row count (0) instead
                    // of the DELETE's. Only treat the delete as failed when the row is
                    // genuinely still present.
                    var historyRowStillExists = await ReceivingHistoryRowExistsAsync(
                        connection,
                        transaction,
                        load
                    );

                    if (historyRowStillExists)
                    {
                        throw new InvalidOperationException(
                            $"No receiving history row matched the delete request for load '{load.LoadNumber}'."
                        );
                    }
                }

                deletedCount++;
            }

            await transaction.CommitAsync();
            return Model_Dao_Result_Factory.Success<int>(deletedCount);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Model_Dao_Result_Factory.Failure<int>(
                $"Failed to delete loads: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Applies one Edit Mode save on a single connection and transaction: every staged deletion
    /// and every changed row commits together, or nothing is committed.
    /// </summary>
    /// <param name="dataSource">The edit source the rows were loaded from.</param>
    /// <param name="changedRows">The rows whose fields differ from what was loaded.</param>
    /// <param name="changedFieldsByKey">
    /// The differing field names for each changed row, keyed by its persisted identity.
    /// </param>
    /// <param name="deletedRows">The rows staged for deletion.</param>
    /// <returns>
    /// The confirmed update and deletion counts, both zero when any call fails and the batch rolls back.
    /// </returns>
    public async Task<Model_Dao_Result<Model_ReceivingEditBatchResult>> ApplyEditBatchAsync(
        Enum_DataSourceType dataSource,
        IReadOnlyList<Model_ReceivingLoad> changedRows,
        IReadOnlyDictionary<string, IReadOnlyList<string>> changedFieldsByKey,
        IReadOnlyList<Model_ReceivingLoad> deletedRows
    )
    {
        ArgumentNullException.ThrowIfNull(changedRows);
        ArgumentNullException.ThrowIfNull(changedFieldsByKey);
        ArgumentNullException.ThrowIfNull(deletedRows);

        if (dataSource == Enum_DataSourceType.Memory)
        {
            return CreateEditBatchFailure(
                "The in-memory edit source has no stored rows to save."
            );
        }

        if (changedRows.Count == 0 && deletedRows.Count == 0)
        {
            return Model_Dao_Result_Factory.Success(Model_ReceivingEditBatchResult.None);
        }

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var transaction = await connection.BeginTransactionAsync();
        try
        {
            var confirmedDeleteCount = 0;
            var confirmedUpdateCount = 0;
            var deletedKeys = new HashSet<string>(StringComparer.Ordinal);

            foreach (var load in deletedRows)
            {
                await DeleteEditRowAsync(connection, transaction, dataSource, load);
                deletedKeys.Add(Helper_Receiving_EditDiff.GetPersistedKey(load));
                confirmedDeleteCount++;
            }

            foreach (var load in changedRows)
            {
                var key =
                    load is null
                        ? throw new InvalidOperationException(MissingIdentityMessage)
                        : Helper_Receiving_EditDiff.GetPersistedKey(load);

                // A row edited before it was staged for deletion is already gone; its edit is moot.
                if (deletedKeys.Contains(key))
                {
                    continue;
                }

                var changedColumns = ResolveChangedColumns(key, changedFieldsByKey);
                if (changedColumns.Length == 0)
                {
                    // A row with no changed column left to write is accounted for without a write.
                    continue;
                }

                await UpdateEditRowAsync(connection, transaction, dataSource, load, changedColumns);
                confirmedUpdateCount++;
            }

            await transaction.CommitAsync();
            return Model_Dao_Result_Factory.Success(
                new Model_ReceivingEditBatchResult
                {
                    ConfirmedUpdateCount = confirmedUpdateCount,
                    ConfirmedDeleteCount = confirmedDeleteCount,
                }
            );
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return CreateEditBatchFailure($"Failed to save the edit batch: {ex.Message}", ex);
        }
    }

    private static async Task DeleteEditRowAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Enum_DataSourceType dataSource,
        Model_ReceivingLoad load
    )
    {
        ArgumentNullException.ThrowIfNull(load);

        if (Helper_Receiving_EditDiff.TryGetPersistedKey(load) is null)
        {
            throw new InvalidOperationException(MissingIdentityMessage);
        }

        var isLabelQueue = dataSource == Enum_DataSourceType.CurrentLabels;

        var rowExists = isLabelQueue
            ? await LabelDataRowExistsAsync(connection, transaction, load)
            : await ReceivingHistoryRowExistsAsync(connection, transaction, load);

        if (!rowExists)
        {
            throw new InvalidOperationException(
                $"No stored row matched the staged deletion for load '{load.LoadNumber}'."
            );
        }

        var parameters = isLabelQueue
            ? CreateLabelDataDeleteParameters(load)
            : CreateHistoryDeleteParameters(load);
        var procedureName = isLabelQueue
            ? "sp_Receiving_LabelData_Delete"
            : "sp_Receiving_Load_Delete";

        var result = await Helper_Database_StoredProcedure.ExecuteInTransactionAsync(
            connection,
            transaction,
            procedureName,
            parameters
        );

        if (!result.Success)
        {
            throw new InvalidOperationException(result.ErrorMessage, result.Exception);
        }

        // Both delete procedures restore FOREIGN_KEY_CHECKS as their final statement, so MySQL
        // reports that trailing SET's row count instead of the DELETE's; the row's absence is the
        // confirmation the call reports.
        var rowStillExists = isLabelQueue
            ? await LabelDataRowExistsAsync(connection, transaction, load)
            : await ReceivingHistoryRowExistsAsync(connection, transaction, load);

        if (rowStillExists)
        {
            throw new InvalidOperationException(
                $"The staged deletion did not remove the row for load '{load.LoadNumber}'."
            );
        }
    }

    private static async Task UpdateEditRowAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Enum_DataSourceType dataSource,
        Model_ReceivingLoad load,
        string changedColumns
    )
    {
        ArgumentNullException.ThrowIfNull(load);

        if (Helper_Receiving_EditDiff.TryGetPersistedKey(load) is null)
        {
            throw new InvalidOperationException(MissingIdentityMessage);
        }

        var isLabelQueue = dataSource == Enum_DataSourceType.CurrentLabels;

        if (isLabelQueue && load.LoadID == Guid.Empty)
        {
            // sp_Receiving_Load_Update aligns the active label queue row by its load identifier only.
            throw new InvalidOperationException(
                $"Cannot update the label queue row for load '{load.LoadNumber}' without a load identifier."
            );
        }

        var rowExists = isLabelQueue
            ? await LabelDataRowExistsByLoadIdAsync(connection, transaction, load)
            : await ReceivingHistoryRowExistsAsync(connection, transaction, load);

        if (!rowExists)
        {
            throw new InvalidOperationException(
                $"No stored row matched the update request for load '{load.LoadNumber}'."
            );
        }

        var result = await Helper_Database_StoredProcedure.ExecuteInTransactionAsync(
            connection,
            transaction,
            "sp_Receiving_Load_Update",
            CreateHistoryUpdateParameters(load, changedColumns)
        );

        if (!result.Success)
        {
            throw new InvalidOperationException(result.ErrorMessage, result.Exception);
        }

        // The update procedure also ends on a SET, so it never reports the UPDATE's row count; the
        // matched row still being present is what confirms the call found its row.
        var rowStillExists = isLabelQueue
            ? await LabelDataRowExistsByLoadIdAsync(connection, transaction, load)
            : await ReceivingHistoryRowExistsAsync(connection, transaction, load);

        if (!rowStillExists)
        {
            throw new InvalidOperationException(
                $"The update did not confirm the row for load '{load.LoadNumber}'."
            );
        }
    }

    private static async Task<bool> LabelDataRowExistsAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Model_ReceivingLoad load
    )
    {
        const string sql = @"
SELECT 1
FROM receiving_label_data
WHERE (@labelDataRecordId IS NOT NULL AND id = @labelDataRecordId)
   OR (
        @labelDataRecordId IS NULL
        AND @loadId IS NOT NULL
        AND @loadId <> ''
        AND load_id = @loadId
   )
LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue(
            "@labelDataRecordId",
            CreateLabelDataRecordIdParameter(load)
        );
        command.Parameters.AddWithValue("@loadId", CreateLoadIdParameter(load));

        var scalar = await command.ExecuteScalarAsync();
        return scalar != null && scalar != DBNull.Value;
    }

    private static async Task<bool> LabelDataRowExistsByLoadIdAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Model_ReceivingLoad load
    )
    {
        const string sql = @"
SELECT 1
FROM receiving_label_data
WHERE @loadId IS NOT NULL
  AND @loadId <> ''
  AND load_id = @loadId
LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@loadId", CreateLoadIdParameter(load));

        var scalar = await command.ExecuteScalarAsync();
        return scalar != null && scalar != DBNull.Value;
    }

    private static string ResolveChangedColumns(
        string key,
        IReadOnlyDictionary<string, IReadOnlyList<string>> changedFieldsByKey
    )
    {
        if (!changedFieldsByKey.TryGetValue(key, out var changedFields) || changedFields is null)
        {
            throw new InvalidOperationException(
                $"No changed fields were recorded for the edit tracked under '{key}'."
            );
        }

        return string.Join(
            ",",
            changedFields
                .Where(field => !string.IsNullOrWhiteSpace(field))
                .Select(field => field.Trim())
                .Where(s_updateColumnMarks.Contains)
                .Distinct(StringComparer.OrdinalIgnoreCase)
        );
    }

    private static object CreateLoadIdParameter(Model_ReceivingLoad load)
    {
        return load.LoadID == Guid.Empty ? DBNull.Value : load.LoadID.ToString();
    }

    private static object CreateHistoryRecordIdParameter(Model_ReceivingLoad load)
    {
        return load.HistoryRecordID is int historyRecordId && historyRecordId > 0
            ? historyRecordId
            : DBNull.Value;
    }

    private static object CreateLabelDataRecordIdParameter(Model_ReceivingLoad load)
    {
        return load.LabelDataRecordID is int labelDataRecordId && labelDataRecordId > 0
            ? labelDataRecordId
            : DBNull.Value;
    }

    private static Dictionary<string, object> CreateHistoryUpdateParameters(
        Model_ReceivingLoad load,
        string changedColumns
    )
    {
        var cleanedPoNumber = CleanPONumber(load.PoNumber);
        object poNumber = cleanedPoNumber is null ? DBNull.Value : cleanedPoNumber;

        return new Dictionary<string, object>
        {
            { "LoadID", CreateLoadIdParameter(load) },
            { "HistoryRecordID", CreateHistoryRecordIdParameter(load) },
            { "PartID", load.PartID },
            { "PartType", load.PartType },
            { "PONumber", poNumber },
            { "POLineNumber", load.PoLineNumber },
            { "LoadNumber", load.LoadNumber },
            { "WeightQuantity", load.WeightQuantity },
            { "HeatLotNumber", load.HeatLotNumber },
            { "InitialLocation", NormalizeLocation(load.InitialLocation) },
            { "PackagesPerLoad", load.PackagesPerLoad },
            { "PackageTypeName", load.PackageTypeName },
            { "WeightPerPackage", load.WeightPerPackage },
            { "IsNonPOItem", load.IsNonPOItem },
            { "ReceivedDate", load.ReceivedDate },
            { "ChangedColumns", changedColumns },
        };
    }

    private static Dictionary<string, object> CreateHistoryDeleteParameters(
        Model_ReceivingLoad load
    )
    {
        return new Dictionary<string, object>
        {
            { "LoadID", CreateLoadIdParameter(load) },
            { "HistoryRecordID", CreateHistoryRecordIdParameter(load) },
        };
    }

    private static Dictionary<string, object> CreateLabelDataDeleteParameters(
        Model_ReceivingLoad load
    )
    {
        return new Dictionary<string, object>
        {
            { "label_data_record_id", CreateLabelDataRecordIdParameter(load) },
            { "load_id", CreateLoadIdParameter(load) },
        };
    }

    private static Model_Dao_Result<Model_ReceivingEditBatchResult> CreateEditBatchFailure(
        string message,
        Exception? exception = null
    )
    {
        var failure = Model_Dao_Result_Factory.Failure<Model_ReceivingEditBatchResult>(
            message,
            exception
        );
        failure.Data = Model_ReceivingEditBatchResult.None;
        return failure;
    }

    public async Task<Model_Dao_Result<List<Model_ReceivingLoad>>> GetHistoryAsync(
        string partID,
        DateTime startDate,
        DateTime endDate
    )
    {
        try
        {
            var loads = new List<Model_ReceivingLoad>();
            var parameters = new Dictionary<string, object>
            {
                { "PartID", partID },
                { "StartDate", startDate },
                { "EndDate", endDate },
            };

            var result = await Helper_Database_StoredProcedure.ExecuteDataTableAsync(
                _connectionString,
                "sp_Receiving_History_Get",
                parameters
            );

            if (result.IsSuccess && result.Data != null)
            {
                foreach (DataRow row in result.Data.Rows)
                {
                    loads.Add(MapRowToLoad(row));
                }
                return Model_Dao_Result_Factory.Success(loads);
            }
            return Model_Dao_Result_Factory.Failure<List<Model_ReceivingLoad>>(result.ErrorMessage);
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_ReceivingLoad>>(
                $"Error retrieving history: {ex.Message}",
                ex
            );
        }
    }

    public async Task<Model_Dao_Result<List<Model_ReceivingPackageAverage>>> GetPartPackageAveragesAsync()
    {
        try
        {
            var result = await Helper_Database_StoredProcedure.ExecuteDataTableAsync(
                _connectionString,
                "sp_Receiving_History_GetPartPackageAverages"
            );

            if (!result.IsSuccess || result.Data is null)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_ReceivingPackageAverage>>(
                    result.ErrorMessage
                );
            }

            var averages = new List<Model_ReceivingPackageAverage>();
            foreach (DataRow row in result.Data.Rows)
            {
                var partId = ReadString(row, "part_id").Trim();
                if (partId.Length == 0)
                {
                    continue;
                }

                averages.Add(
                    new Model_ReceivingPackageAverage
                    {
                        PartID = partId,
                        LoadCount = ReadInt(row, "load_count"),
                        TotalWeightQuantity = ReadDecimal(row, "total_weight_quantity"),
                        PackageTypeName = ReadString(row, "package_type_name").Trim(),
                    }
                );
            }

            return Model_Dao_Result_Factory.Success(averages);
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_ReceivingPackageAverage>>(
                $"Error retrieving package averages: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Loads receiving history rows for the Reprint Labels page, including whether each row is
    /// already queued for reprint (an <c>is_reprint = 1</c> row exists in receiving_label_data).
    /// </summary>
    public async Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> GetReprintHistoryAsync(
        Model_ReprintHistoryFilter filter
    )
    {
        var parameters = new Dictionary<string, object>
        {
            { "p_start_date", filter.StartDate is null ? DBNull.Value : filter.StartDate.Value.Date },
            { "p_end_date", filter.EndDate is null ? DBNull.Value : filter.EndDate.Value.Date },
            {
                "p_search_by",
                string.IsNullOrWhiteSpace(filter.SearchBy) ? "part" : filter.SearchBy
            },
            {
                "p_search_text",
                string.IsNullOrWhiteSpace(filter.SearchText) ? "" : filter.SearchText.Trim()
            },
        };

        return await Helper_Database_StoredProcedure.ExecuteListAsync(
            _connectionString,
            "sp_Receiving_History_GetForReprint",
            MapReprintHistoryRow,
            parameters
        );
    }

    private static Model_ReprintHistoryRow MapReprintHistoryRow(IDataReader reader)
    {
        var poNumber = reader.IsDBNull(reader.GetOrdinal("po_number"))
            ? string.Empty
            : reader.GetString(reader.GetOrdinal("po_number")).Trim();
        var loadNumber = reader.IsDBNull(reader.GetOrdinal("load_number"))
            ? (int?)null
            : reader.GetInt32(reader.GetOrdinal("load_number"));
        var labelNumber = reader.IsDBNull(reader.GetOrdinal("label_number"))
            ? (int?)null
            : reader.GetInt32(reader.GetOrdinal("label_number"));
        var heat = reader.IsDBNull(reader.GetOrdinal("heat"))
            ? string.Empty
            : reader.GetString(reader.GetOrdinal("heat")).Trim();
        var heatShapeCode = reader.IsDBNull(reader.GetOrdinal("heat_shape_code"))
            ? string.Empty
            : reader.GetString(reader.GetOrdinal("heat_shape_code"));
        var heatColorCode = reader.IsDBNull(reader.GetOrdinal("heat_color_code"))
            ? string.Empty
            : reader.GetString(reader.GetOrdinal("heat_color_code"));
        var location = reader.IsDBNull(reader.GetOrdinal("location"))
            ? string.Empty
            : reader.GetString(reader.GetOrdinal("location")).Trim();
        var createdAt = reader.IsDBNull(reader.GetOrdinal("created_at"))
            ? DateTime.MinValue
            : reader.GetDateTime(reader.GetOrdinal("created_at"));
        var queuedBy = reader.IsDBNull(reader.GetOrdinal("queued_by"))
            ? string.Empty
            : reader.GetString(reader.GetOrdinal("queued_by")).Trim();
        var queuedAt = reader.IsDBNull(reader.GetOrdinal("queued_at"))
            ? (DateTime?)null
            : reader.GetDateTime(reader.GetOrdinal("queued_at"));

        return new Model_ReprintHistoryRow
        {
            HistoryId = reader.GetInt32(reader.GetOrdinal("history_id")).ToString(),
            RecordDate = reader.GetDateTime(reader.GetOrdinal("record_date")),
            Part = reader.GetString(reader.GetOrdinal("part_id")),
            Quantity = reader.IsDBNull(reader.GetOrdinal("quantity"))
                ? 0m
                : Convert.ToDecimal(reader.GetValue(reader.GetOrdinal("quantity"))),
            Reference = BuildReceivingReference(poNumber, loadNumber, labelNumber),
            LoadId = ReadLoadId(reader),
            HeatLot = heat,
            HeatShapeCode = heatShapeCode,
            HeatColorCode = heatColorCode,
            Location = location,
            CreatedAt = createdAt,
            QueuedBy = queuedBy,
            QueuedAt = queuedAt,
            AlreadyQueued =
                !reader.IsDBNull(reader.GetOrdinal("already_queued"))
                && reader.GetInt32(reader.GetOrdinal("already_queued")) == 1,
        };
    }

    /// <summary>
    /// Reads <c>load_id</c>, which is a <c>CHAR(36)</c>. MySql.Data hands that column back as a
    /// <see cref="Guid"/> rather than a string, so a plain <c>GetString</c> throws an invalid cast.
    /// </summary>
    private static string ReadLoadId(IDataReader reader)
    {
        var ordinal = reader.GetOrdinal("load_id");
        if (reader.IsDBNull(ordinal))
        {
            return string.Empty;
        }

        return reader.GetValue(ordinal) switch
        {
            Guid guid => guid.ToString("D"),
            string text => text.Trim(),
            var other => Convert.ToString(other)?.Trim() ?? string.Empty,
        };
    }

    private static string BuildReceivingReference(
        string poNumber,
        int? loadNumber,
        int? labelNumber
    )
    {
        if (!string.IsNullOrWhiteSpace(poNumber))
        {
            return poNumber;
        }

        if (loadNumber.HasValue)
        {
            return $"Load {loadNumber.Value}";
        }

        return labelNumber.HasValue ? $"Label {labelNumber.Value}" : string.Empty;
    }

    public async Task<Model_Dao_Result<List<Model_ReceivingLoad>>> GetAllAsync(
        DateTime startDate,
        DateTime endDate
    )
    {
        try
        {
            var loads = new List<Model_ReceivingLoad>();
            var parameters = new Dictionary<string, object>
            {
                { "StartDate", startDate },
                { "EndDate", endDate },
            };

            var result = await Helper_Database_StoredProcedure.ExecuteDataTableAsync(
                _connectionString,
                "sp_Receiving_Load_GetAll",
                parameters
            );

            if (result.IsSuccess && result.Data != null)
            {
                foreach (DataRow row in result.Data.Rows)
                {
                    loads.Add(MapRowToLoad(row));
                }
                return Model_Dao_Result_Factory.Success(loads);
            }
            return Model_Dao_Result_Factory.Failure<List<Model_ReceivingLoad>>(result.ErrorMessage);
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_ReceivingLoad>>(
                $"Error retrieving all loads: {ex.Message}",
                ex
            );
        }
    }

    public async Task<Model_Dao_Result<int>> ClearLabelDataToHistoryAsync(string archivedBy)
    {
        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new MySqlCommand(
                "sp_Receiving_LabelData_ClearToHistory",
                connection
            )
            {
                CommandType = CommandType.StoredProcedure,
            };

            command.Parameters.AddWithValue("p_archived_by", archivedBy ?? "SYSTEM");

            var rowsMovedParam = new MySqlParameter("p_rows_moved", MySqlDbType.Int32)
            {
                Direction = ParameterDirection.Output,
            };
            command.Parameters.Add(rowsMovedParam);

            var batchIdParam = new MySqlParameter("p_archive_batch_id", MySqlDbType.VarChar, 36)
            {
                Direction = ParameterDirection.Output,
            };
            command.Parameters.Add(batchIdParam);

            var statusParam = new MySqlParameter("p_status", MySqlDbType.Int32)
            {
                Direction = ParameterDirection.Output,
            };
            command.Parameters.Add(statusParam);

            var errorParam = new MySqlParameter("p_error_message", MySqlDbType.VarChar, 1000)
            {
                Direction = ParameterDirection.Output,
            };
            command.Parameters.Add(errorParam);

            await command.ExecuteNonQueryAsync();

            var status = statusParam.Value == DBNull.Value ? 1 : Convert.ToInt32(statusParam.Value);
            var errorMessage =
                errorParam.Value == DBNull.Value ? null : errorParam.Value?.ToString();

            if (status != 0)
            {
                return Model_Dao_Result_Factory.Failure<int>(
                    errorMessage ?? "Clear Label Data failed"
                );
            }

            var rowsMoved =
                rowsMovedParam.Value == DBNull.Value ? 0 : Convert.ToInt32(rowsMovedParam.Value);
            return new Model_Dao_Result<int>
            {
                Success = true,
                Data = rowsMoved,
                AffectedRows = rowsMoved,
                ErrorMessage = string.Empty,
            };
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<int>(
                $"Failed to clear label data to history: {ex.Message}",
                ex
            );
        }
    }

    private Model_ReceivingLoad MapRowToLoad(DataRow row)
    {
        return new Model_ReceivingLoad
        {
            HistoryRecordID = ReadNullableInt(row, "id"),
            LoadID = ReadGuid(row, "load_id", "load_guid"),
            PartID = ReadString(row, "part_id"),
            PartDescription = ReadString(row, "part_description"),
            PartType = ReadString(row, "part_type"),
            PoNumber = ReadNullableString(row, "po_number"),
            PoLineNumber = ReadString(row, "po_line_number"),
            PoVendor = ReadString(row, "po_vendor", "vendor_name"),
            PoStatus = ReadString(row, "po_status"),
            PoDueDate = ReadNullableDateTime(row, "po_due_date"),
            QtyOrdered = ReadDecimal(row, "qty_ordered"),
            UnitOfMeasure = string.IsNullOrWhiteSpace(ReadString(row, "unit_of_measure"))
                ? "EA"
                : ReadString(row, "unit_of_measure"),
            RemainingQuantity = ReadInt(row, "remaining_quantity"),
            LoadNumber = ReadInt(row, "load_number", "label_number"),
            WeightQuantity = ReadDecimal(row, "quantity", "weight_quantity"),
            HeatLotNumber = ReadString(row, "heat"),
            HeatShapeCode = ReadString(row, "heat_shape_code"),
            HeatColorCode = ReadString(row, "heat_color_code"),
            InitialLocation = ReadString(row, "initial_location"),
            PackagesPerLoad = ReadInt(row, "packages_per_load"),
            PackageTypeName = ReadString(row, "package_type_name"),
            WeightPerPackage = ReadDecimal(row, "weight_per_package"),
            IsNonPOItem = ReadBool(row, "is_non_po_item"),
            ReceivedDate = ReadDateTime(row, "received_date"),
            CreatedAt = ReadNullableDateTime(row, "created_at"),
            UserId = ReadNullableString(row, "user_id"),
            EmployeeNumber = ReadInt(row, "employee_number"),
            IsQualityHoldRequired = ReadBool(row, "is_quality_hold_required"),
            IsQualityHoldAcknowledged = ReadBool(row, "is_quality_hold_acknowledged"),
            QualityHoldRestrictionType = ReadString(row, "quality_hold_restriction_type"),
        };
    }

    private static bool HasColumn(DataRow row, string columnName)
    {
        return row.Table.Columns.Contains(columnName);
    }

    private static object? ReadValue(DataRow row, params string[] columnNames)
    {
        foreach (var columnName in columnNames)
        {
            if (HasColumn(row, columnName) && row[columnName] != DBNull.Value)
            {
                return row[columnName];
            }
        }

        return null;
    }

    private static string ReadString(DataRow row, params string[] columnNames)
    {
        return ReadValue(row, columnNames)?.ToString() ?? string.Empty;
    }

    private static string? ReadNullableString(DataRow row, params string[] columnNames)
    {
        return ReadValue(row, columnNames)?.ToString();
    }

    private static int ReadInt(DataRow row, params string[] columnNames)
    {
        var value = ReadValue(row, columnNames);
        if (value is null)
        {
            return 0;
        }

        return Convert.ToInt32(value);
    }

    private static int? ReadNullableInt(DataRow row, params string[] columnNames)
    {
        var value = ReadValue(row, columnNames);
        return value is null ? null : Convert.ToInt32(value);
    }

    private static decimal ReadDecimal(DataRow row, params string[] columnNames)
    {
        var value = ReadValue(row, columnNames);
        if (value is null)
        {
            return 0;
        }

        return Convert.ToDecimal(value);
    }

    private static bool ReadBool(DataRow row, params string[] columnNames)
    {
        var value = ReadValue(row, columnNames);
        if (value is null)
        {
            return false;
        }

        return Convert.ToBoolean(value);
    }

    private static DateTime ReadDateTime(DataRow row, params string[] columnNames)
    {
        var value = ReadValue(row, columnNames);
        if (value is null)
        {
            return DateTime.Now;
        }

        return Convert.ToDateTime(value);
    }

    private static DateTime? ReadNullableDateTime(DataRow row, params string[] columnNames)
    {
        var value = ReadValue(row, columnNames);
        return value is null ? null : Convert.ToDateTime(value);
    }

    private static Guid ReadGuid(DataRow row, params string[] columnNames)
    {
        var value = ReadValue(row, columnNames);
        if (value is null)
        {
            return Guid.Empty;
        }

        var raw = value.ToString();
        return Guid.TryParse(raw, out var parsed) ? parsed : Guid.Empty;
    }

    /// <summary>
    /// Reads this module's history for the shared master label dialog: one row per bundle in the
    /// date range, optionally narrowed to one part number.
    /// </summary>
    /// <param name="from">First day to include.</param>
    /// <param name="to">Last day to include.</param>
    /// <param name="partId">Part number to narrow to, or null for every part.</param>
    /// <returns>The matching rows, or the failure that stopped the read.</returns>
    public async Task<Model_Dao_Result<List<Model_MasterLabelSourceRow>>> GetMasterLabelHistoryAsync(
        DateOnly from,
        DateOnly to,
        string? partId
    )
    {
        var parameters = new Dictionary<string, object>
        {
            { "p_start_date", from.ToDateTime(TimeOnly.MinValue) },
            { "p_end_date", to.ToDateTime(TimeOnly.MinValue) },
            { "p_part_id", string.IsNullOrWhiteSpace(partId) ? DBNull.Value : partId.Trim() },
        };

        var result = await Helper_Database_StoredProcedure.ExecuteDataTableAsync(
            _connectionString,
            "sp_Receiving_History_GetForMasterLabel",
            parameters
        );

        if (!result.IsSuccess || result.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_MasterLabelSourceRow>>(
                result.ErrorMessage
            );
        }

        var rows = new List<Model_MasterLabelSourceRow>();
        foreach (DataRow row in result.Data.Rows)
        {
            rows.Add(Helper_MasterLabelHistoryRow.Map(row, "Receiving"));
        }

        return Model_Dao_Result_Factory.Success(rows);
    }

    /// <summary>
    /// Lists the distinct part numbers held by the live queue and the archive for a date range, so
    /// the master label dialog can suggest a part as the operator types.
    /// </summary>
    /// <param name="from">First day to include.</param>
    /// <param name="to">Last day to include.</param>
    /// <returns>The distinct part numbers, or the failure that stopped the read.</returns>
    public async Task<Model_Dao_Result<List<string>>> GetMasterLabelPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    )
    {
        var parameters = new Dictionary<string, object>
        {
            { "p_start_date", from.ToDateTime(TimeOnly.MinValue) },
            { "p_end_date", to.ToDateTime(TimeOnly.MinValue) },
        };

        var result = await Helper_Database_StoredProcedure.ExecuteDataTableAsync(
            _connectionString,
            "sp_Receiving_MasterLabelParts_GetRange",
            parameters
        );

        if (!result.IsSuccess || result.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<List<string>>(result.ErrorMessage);
        }

        var parts = new List<string>();
        foreach (DataRow row in result.Data.Rows)
        {
            var part = row[0] is null or DBNull ? string.Empty : row[0].ToString() ?? string.Empty;
            if (part.Length > 0)
            {
                parts.Add(part);
            }
        }

        return Model_Dao_Result_Factory.Success(parts);
    }
}
