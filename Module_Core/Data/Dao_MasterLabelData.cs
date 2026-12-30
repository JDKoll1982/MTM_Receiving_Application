using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.Database;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Module_Core.Data;

/// <summary>
/// Data access for the master label table that LabelView 2022 reads directly over ODBC. Every
/// write goes through a stored procedure, and a multi-label save runs in one transaction.
/// </summary>
public class Dao_MasterLabelData : IDao_MasterLabelData
{
    private readonly string _connectionString;

    public Dao_MasterLabelData(string connectionString)
    {
        _connectionString =
            connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public async Task<Model_Dao_Result<int>> InsertAsync(Model_MasterLabel label)
    {
        if (label is null)
        {
            return Model_Dao_Result_Factory.Failure<int>("A master label is required");
        }

        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            var inserted = await InsertOneAsync(
                connection,
                (MySqlTransaction)transaction,
                label
            );

            if (!inserted.IsSuccess)
            {
                await transaction.RollbackAsync();
                return inserted;
            }

            await transaction.CommitAsync();
            return inserted;
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<int>(
                $"Failed to save the master label: {ex.Message}",
                ex
            );
        }
    }

    public async Task<Model_Dao_Result<int>> InsertManyAsync(IReadOnlyList<Model_MasterLabel> labels)
    {
        if (labels is null || labels.Count == 0)
        {
            return Model_Dao_Result_Factory.Success<int>(0);
        }

        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            foreach (var label in labels)
            {
                var inserted = await InsertOneAsync(
                    connection,
                    (MySqlTransaction)transaction,
                    label
                );

                if (!inserted.IsSuccess)
                {
                    await transaction.RollbackAsync();
                    return Model_Dao_Result_Factory.Failure<int>(
                        inserted.ErrorMessage,
                        inserted.Exception
                    );
                }
            }

            await transaction.CommitAsync();
            return Model_Dao_Result_Factory.Success<int>(labels.Count, labels.Count);
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<int>(
                $"Failed to save the master labels: {ex.Message}",
                ex
            );
        }
    }

    public async Task<Model_Dao_Result<List<Model_MasterLabel>>> GetByOperatorAsync(
        string module,
        int operatorEmployeeNumber
    )
    {
        return await Helper_Database_StoredProcedure.ExecuteListAsync(
            _connectionString,
            "sp_MasterLabelData_GetByOperator",
            MapFromReader,
            new Dictionary<string, object>
            {
                { "module", module },
                { "operator_employee_number", operatorEmployeeNumber },
            }
        );
    }

    public async Task<Model_Dao_Result<int>> ClearByOperatorAsync(
        string module,
        int employeeNumber,
        bool clearAll
    )
    {
        try
        {
            await using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new MySqlCommand(
                "sp_MasterLabelData_ClearByOperator",
                connection
            )
            {
                CommandType = CommandType.StoredProcedure,
            };

            command.Parameters.AddWithValue("p_module", module);
            command.Parameters.AddWithValue("p_employee_number", employeeNumber);
            command.Parameters.AddWithValue("p_clear_all", clearAll);

            var rowsDeletedParam = new MySqlParameter("p_rows_deleted", MySqlDbType.Int32)
            {
                Direction = ParameterDirection.Output,
            };
            command.Parameters.Add(rowsDeletedParam);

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
            if (status != 0)
            {
                return Model_Dao_Result_Factory.Failure<int>(
                    errorParam.Value == DBNull.Value
                        ? "Clearing master labels failed"
                        : errorParam.Value?.ToString()
                );
            }

            var rowsDeleted =
                rowsDeletedParam.Value == DBNull.Value ? 0 : Convert.ToInt32(rowsDeletedParam.Value);

            return Model_Dao_Result_Factory.Success<int>(rowsDeleted, rowsDeleted);
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<int>(
                $"Failed to clear master labels: {ex.Message}",
                ex
            );
        }
    }

    private static async Task<Model_Dao_Result<int>> InsertOneAsync(
        MySqlConnection connection,
        MySqlTransaction transaction,
        Model_MasterLabel label
    )
    {
        await using var command = new MySqlCommand(
            "sp_MasterLabelData_Insert",
            connection,
            transaction
        )
        {
            CommandType = CommandType.StoredProcedure,
        };

        command.Parameters.AddWithValue("p_module", label.Module);
        command.Parameters.AddWithValue("p_operator_employee_number", label.OperatorEmployeeNumber);
        command.Parameters.AddWithValue("p_operator_name", label.OperatorName);
        command.Parameters.AddWithValue("p_work_date", label.WorkDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("p_po_number", (object?)label.PoNumber ?? string.Empty);
        command.Parameters.AddWithValue("p_part_id", label.PartId);
        command.Parameters.AddWithValue("p_location", (object?)label.Location ?? string.Empty);
        command.Parameters.AddWithValue("p_piece_quantity", label.PieceQuantity);
        command.Parameters.AddWithValue("p_source_row_count", label.SourceRowCount);
        command.Parameters.AddWithValue("p_lot_numbers", label.LotNumbers);
        command.Parameters.AddWithValue("p_row_data", label.RowData);
        command.Parameters.AddWithValue("p_line_data", label.LineData ?? string.Empty);
        command.Parameters.AddWithValue("p_label_index", label.LabelIndex);
        command.Parameters.AddWithValue("p_created_by", label.CreatedBy);

        var newIdParam = new MySqlParameter("p_new_id", MySqlDbType.Int32)
        {
            Direction = ParameterDirection.Output,
        };
        command.Parameters.Add(newIdParam);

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
        if (status != 0)
        {
            return Model_Dao_Result_Factory.Failure<int>(
                errorParam.Value == DBNull.Value
                    ? "Saving the master label failed"
                    : errorParam.Value?.ToString()
            );
        }

        var newId = newIdParam.Value == DBNull.Value ? 0 : Convert.ToInt32(newIdParam.Value);
        return Model_Dao_Result_Factory.Success<int>(newId);
    }

    private static Model_MasterLabel MapFromReader(IDataReader reader)
    {
        var poNumber = reader.IsDBNull(reader.GetOrdinal("po_number"))
            ? null
            : reader.GetString(reader.GetOrdinal("po_number"));
        var partId = reader.GetString(reader.GetOrdinal("part_id"));
        var pieceQuantity = Convert.ToDecimal(reader.GetValue(reader.GetOrdinal("piece_quantity")));
        var lineData = reader.IsDBNull(reader.GetOrdinal("line_data"))
            ? string.Empty
            : reader.GetString(reader.GetOrdinal("line_data"));

        return new Model_MasterLabel
        {
            Id = reader.GetInt32(reader.GetOrdinal("id")),
            Module = reader.GetString(reader.GetOrdinal("module")),
            OperatorEmployeeNumber = reader.GetInt32(
                reader.GetOrdinal("operator_employee_number")
            ),
            OperatorName = reader.GetString(reader.GetOrdinal("operator_name")),
            WorkDate = DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("work_date"))),
            PoNumber = poNumber,
            PartId = partId,
            Location = reader.IsDBNull(reader.GetOrdinal("location"))
                ? null
                : reader.GetString(reader.GetOrdinal("location")),
            PieceQuantity = pieceQuantity,
            SourceRowCount = reader.GetInt32(reader.GetOrdinal("source_row_count")),
            LotNumbers = reader.GetString(reader.GetOrdinal("lot_numbers")),
            RowData = reader.GetString(reader.GetOrdinal("row_data")),
            LineData = lineData,
            Lines = Helper_MasterLabelLines.Parse(lineData, partId, poNumber, pieceQuantity),
            LabelIndex = reader.GetInt32(reader.GetOrdinal("label_index")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
            CreatedBy = reader.GetString(reader.GetOrdinal("created_by")),
        };
    }
}
