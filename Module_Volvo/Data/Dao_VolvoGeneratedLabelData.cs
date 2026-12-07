using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Helpers.Database;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Volvo.Models;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Module_Volvo.Data;

/// <summary>
/// Data access for the dedicated Volvo generated-label queue and archive tables.
/// </summary>
public class Dao_VolvoGeneratedLabelData : IDao_VolvoGeneratedLabelData
{
    private readonly string _connectionString;

    public Dao_VolvoGeneratedLabelData(string connectionString)
    {
        _connectionString =
            connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public async Task<Model_Dao_Result<int>> ReplaceForShipmentAsync(
        int shipmentId,
        List<Model_VolvoGeneratedLabelData> rows
    )
    {
        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            var deleteResult = await Helper_Database_StoredProcedure.ExecuteInTransactionAsync(
                connection,
                (MySqlTransaction)transaction,
                "sp_Volvo_GeneratedLabelData_DeleteByShipment",
                new Dictionary<string, object> { { "shipment_id", shipmentId } }
            );

            if (!deleteResult.IsSuccess)
            {
                await transaction.RollbackAsync();
                return Model_Dao_Result_Factory.Failure<int>(
                    deleteResult.ErrorMessage ?? "Failed to clear existing generated label rows",
                    deleteResult.Exception
                );
            }

            foreach (var row in rows)
            {
                var insertResult = await Helper_Database_StoredProcedure.ExecuteInTransactionAsync(
                    connection,
                    (MySqlTransaction)transaction,
                    "sp_Volvo_GeneratedLabelData_Insert",
                    new Dictionary<string, object>
                    {
                        { "shipment_id", row.ShipmentId },
                        { "shipment_number", row.ShipmentNumber },
                        { "shipment_date", row.ShipmentDate.Date },
                        { "part_number", row.PartNumber },
                        { "quantity", row.Quantity },
                        { "skid_number", row.SkidNumber },
                        { "total_skids", row.TotalSkids },
                        { "part_description", row.PartDescription },
                        { "employee_number", row.EmployeeNumber ?? (object)DBNull.Value },
                    }
                );

                if (!insertResult.IsSuccess)
                {
                    await transaction.RollbackAsync();
                    return Model_Dao_Result_Factory.Failure<int>(
                        insertResult.ErrorMessage
                            ?? $"Failed to insert generated label row for part {row.PartNumber}",
                        insertResult.Exception
                    );
                }
            }

            await transaction.CommitAsync();
            return Model_Dao_Result_Factory.Success<int>(rows.Count);
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<int>(
                $"Failed to replace generated Volvo label data: {ex.Message}",
                ex
            );
        }
    }

    public async Task<
        Model_Dao_Result<List<Model_VolvoGeneratedLabelData>>
    > GetActiveLabelDataAsync()
    {
        return await Helper_Database_StoredProcedure.ExecuteListAsync(
            _connectionString,
            "sp_Volvo_GeneratedLabelData_GetAll",
            MapFromReader
        );
    }

    public async Task<Model_Dao_Result<int>> DeleteByShipmentAsync(int shipmentId)
    {
        var result = await Helper_Database_StoredProcedure.ExecuteNonQueryAsync(
            _connectionString,
            "sp_Volvo_GeneratedLabelData_DeleteByShipment",
            new Dictionary<string, object> { { "shipment_id", shipmentId } }
        );

        return result.IsSuccess
            ? Model_Dao_Result_Factory.Success<int>(result.AffectedRows)
            : Model_Dao_Result_Factory.Failure<int>(
                result.ErrorMessage ?? "Failed to delete generated label rows",
                result.Exception
            );
    }

    public async Task<Model_Dao_Result<int>> ClearToHistoryAsync(
        string archivedBy,
        int employeeNumber,
        bool clearAllRows
    )
    {
        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new MySqlCommand(
                "sp_Volvo_GeneratedLabelData_ClearToHistory",
                connection
            )
            {
                CommandType = CommandType.StoredProcedure,
            };

            command.Parameters.AddWithValue("p_archived_by", archivedBy ?? "SYSTEM");
            command.Parameters.AddWithValue("p_employee_number", employeeNumber);
            command.Parameters.AddWithValue("p_clear_all", clearAllRows);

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
                    errorMessage ?? "Clear generated label data failed"
                );
            }

            var rowsMoved =
                rowsMovedParam.Value == DBNull.Value ? 0 : Convert.ToInt32(rowsMovedParam.Value);

            return Model_Dao_Result_Factory.Success<int>(rowsMoved);
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<int>(
                $"Failed to clear generated Volvo label data to history: {ex.Message}",
                ex
            );
        }
    }

    private static Model_VolvoGeneratedLabelData MapFromReader(IDataReader reader)
    {
        return new Model_VolvoGeneratedLabelData
        {
            Id = reader.GetInt32(reader.GetOrdinal("id")),
            ShipmentId = reader.GetInt32(reader.GetOrdinal("shipment_id")),
            ShipmentNumber = reader.GetInt32(reader.GetOrdinal("shipment_number")),
            ShipmentDate = reader.GetDateTime(reader.GetOrdinal("shipment_date")),
            PartNumber = reader.GetString(reader.GetOrdinal("part_number")),
            Quantity = reader.GetInt32(reader.GetOrdinal("quantity")),
            SkidNumber = reader.GetInt32(reader.GetOrdinal("skid_number")),
            TotalSkids = reader.GetInt32(reader.GetOrdinal("total_skids")),
            PartDescription = reader.GetString(reader.GetOrdinal("part_description")),
            EmployeeNumber = reader.IsDBNull(reader.GetOrdinal("employee_number"))
                ? null
                : reader.GetInt32(reader.GetOrdinal("employee_number")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
            UpdatedAt = reader.GetDateTime(reader.GetOrdinal("updated_at")),
        };
    }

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
            "sp_Volvo_GeneratedLabelHistory_GetForReprint",
            MapReprintHistoryRow,
            parameters
        );
    }

    public async Task<Model_Dao_Result<int>> InsertFromHistoryAsync(
        int historyId,
        string queuedBy,
        int employeeNumber
    )
    {
        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new MySqlCommand(
                "sp_Volvo_GeneratedLabelData_InsertFromHistory",
                connection
            )
            {
                CommandType = CommandType.StoredProcedure,
            };

            command.Parameters.AddWithValue("p_history_id", historyId);
            command.Parameters.AddWithValue("p_queued_by", queuedBy ?? "SYSTEM");
            command.Parameters.AddWithValue("p_employee_number", employeeNumber);

            await using var reader = await command.ExecuteReaderAsync();
            int inserted = 0;
            if (await reader.ReadAsync())
            {
                inserted = Convert.ToInt32(reader["rows_inserted"]);
            }

            return Model_Dao_Result_Factory.Success<int>(inserted);
        }
        catch (MySqlException ex) when (ex.Number == 1644)
        {
            // SQLSTATE 45000 — already queued for reprint
            return Model_Dao_Result_Factory.Failure<int>(ex.Message, ex);
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<int>(
                $"Error queuing history record {historyId} for reprint: {ex.Message}",
                ex
            );
        }
    }

    private static Model_ReprintHistoryRow MapReprintHistoryRow(IDataReader reader)
    {
        var description = reader.IsDBNull(reader.GetOrdinal("part_description"))
            ? string.Empty
            : reader.GetString(reader.GetOrdinal("part_description")).Trim();
        var shipmentNumber = reader.IsDBNull(reader.GetOrdinal("shipment_number"))
            ? 0
            : reader.GetInt32(reader.GetOrdinal("shipment_number"));

        return new Model_ReprintHistoryRow
        {
            HistoryId = reader.GetInt32(reader.GetOrdinal("history_id")).ToString(),
            RecordDate = reader.GetDateTime(reader.GetOrdinal("record_date")),
            Part = reader.GetString(reader.GetOrdinal("part_number")),
            Quantity = reader.IsDBNull(reader.GetOrdinal("quantity"))
                ? 0m
                : Convert.ToDecimal(reader.GetValue(reader.GetOrdinal("quantity"))),
            Reference = shipmentNumber > 0 ? $"Ship {shipmentNumber}" : description,
            AlreadyQueued =
                !reader.IsDBNull(reader.GetOrdinal("already_queued"))
                && reader.GetInt32(reader.GetOrdinal("already_queued")) == 1,
        };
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
            "sp_Volvo_GeneratedLabelHistory_GetForMasterLabel",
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
            rows.Add(Helper_MasterLabelHistoryRow.Map(row, "Volvo"));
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
            "sp_Volvo_MasterLabelParts_GetRange",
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
