using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;
using MTM_Receiving_Application.Module_Core.Helpers.Database;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual;

public class Dao_InforVisualPart
{
    private readonly string _connectionString;
    private readonly IService_LoggingUtility? _logger;
    private readonly Interface_InforVisualQueryGateway _queries;

    public Dao_InforVisualPart(
        string inforVisualConnectionString,
        IService_LoggingUtility? logger = null,
        Interface_InforVisualQueryGateway? queries = null
    )
    {
        ValidateReadOnlyConnection(inforVisualConnectionString);
        _connectionString = inforVisualConnectionString;
        _logger = logger;
        _queries = queries ?? new Service_InforVisualQueryGateway(inforVisualConnectionString, logger);
    }


    private static string ReadOptionalString(System.Data.IDataRecord reader, string columnName)
    {
        for (var index = 0; index < reader.FieldCount; index++)
        {
            if (!string.Equals(reader.GetName(index), columnName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return reader.IsDBNull(index) ? string.Empty : reader.GetValue(index)?.ToString() ?? string.Empty;
        }

        return string.Empty;
    }

    private static void ValidateReadOnlyConnection(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentNullException(nameof(connectionString));
        }

        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString);

            if (builder.ApplicationIntent != ApplicationIntent.ReadOnly)
            {
                throw new InvalidOperationException(
                    $"CONSTITUTIONAL VIOLATION: Infor Visual DAO requires ApplicationIntent=ReadOnly. "
                        + $"Current ApplicationIntent: {builder.ApplicationIntent}. "
                        + $"Writing to Infor Visual ERP database is STRICTLY PROHIBITED. "
                        + "See Constitution Principle X: Infor Visual DAO Architecture."
                );
            }
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(
                $"Invalid Infor Visual connection string format: {ex.Message}",
                ex
            );
        }
    }

    public async Task<Model_Dao_Result<Model_InforVisualPartInfo>> GetByPartNumberAsync(
        string partNumber
    )
    {
        try
        {
            _logger?.LogInfo($"Retrieving part by number: {partNumber}");
            var rowsResult = await _queries.ReadAsync(
                "receiving_part_by_number",
                "03_GetPartByNumber.sql",
                new Dictionary<string, object?> { ["@PartNumber"] = partNumber },
                new Dictionary<string, object?> { ["p_part_number"] = partNumber });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<Model_InforVisualPartInfo>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }

            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);
            if (await reader.ReadAsync())
            {
                var part = new Model_InforVisualPartInfo
                {
                    PartNumber = reader["PartNumber"].ToString() ?? string.Empty,
                    Description = reader["Description"].ToString() ?? string.Empty,
                    PartType = ReadOptionalString(reader, "PartType"),
                    UnitCost = Convert.ToDecimal(reader["UnitCost"]),
                    PrimaryUom = reader["PrimaryUom"].ToString() ?? "EA",
                    OnHandQty = Convert.ToDecimal(reader["OnHandQty"]),
                    AllocatedQty = Convert.ToDecimal(reader["AllocatedQty"]),
                    AvailableQty = Convert.ToDecimal(reader["AvailableQty"]),
                    DefaultSite = reader["DefaultSite"].ToString() ?? "002",
                    PartStatus = reader["PartStatus"].ToString() ?? "ACTIVE",
                    ProductLine = reader["ProductLine"].ToString() ?? string.Empty,
                };
                _logger?.LogInfo($"Found part: {partNumber}");
                return Model_Dao_Result_Factory.Success(part);
            }

            _logger?.LogWarning($"Part not found: {partNumber}");
            return Model_Dao_Result_Factory.Failure<Model_InforVisualPartInfo>("Part not found");
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error retrieving part {partNumber}: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<Model_InforVisualPartInfo>(
                $"Error retrieving part {partNumber}: {ex.Message}",
                ex
            );
        }
    }

    public async Task<
        Model_Dao_Result<List<Model_InforVisualPartInfo>>
    > SearchPartsByDescriptionAsync(string searchTerm, int maxResults = 50)
    {
        try
        {
            _logger?.LogInfo($"Searching parts by description: '{searchTerm}' (Max: {maxResults})");
            var rowsResult = await _queries.ReadAsync(
                "receiving_part_description_search",
                "04_SearchPartsByDescription.sql",
                new Dictionary<string, object?>
                {
                    ["@SearchTerm"] = searchTerm,
                    ["@MaxResults"] = maxResults,
                },
                new Dictionary<string, object?>
                {
                    ["p_search_term"] = searchTerm,
                    ["p_max_results"] = maxResults,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualPartInfo>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }

            var list = new List<Model_InforVisualPartInfo>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);
            while (await reader.ReadAsync())
            {
                list.Add(
                    new Model_InforVisualPartInfo
                    {
                        PartNumber = reader["PartNumber"].ToString() ?? string.Empty,
                        Description = reader["Description"].ToString() ?? string.Empty,
                        PartType = ReadOptionalString(reader, "PartType"),
                        UnitCost = Convert.ToDecimal(reader["UnitCost"]),
                        PrimaryUom = reader["PrimaryUom"].ToString() ?? "EA",
                        OnHandQty = Convert.ToDecimal(reader["OnHandQty"]),
                        AllocatedQty = Convert.ToDecimal(reader["AllocatedQty"]),
                        AvailableQty = Convert.ToDecimal(reader["AvailableQty"]),
                        DefaultSite = reader["DefaultSite"].ToString() ?? "002",
                        PartStatus = reader["PartStatus"].ToString() ?? "ACTIVE",
                        ProductLine = reader["ProductLine"].ToString() ?? string.Empty,
                    }
                );
            }

            _logger?.LogInfo($"Found {list.Count} parts matching '{searchTerm}'");
            return Model_Dao_Result_Factory.Success(list);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error searching parts: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualPartInfo>>(
                $"Error searching parts: {ex.Message}",
                ex
            );
        }
    }
}
