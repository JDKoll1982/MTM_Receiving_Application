using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;
using MTM_Receiving_Application.Module_Core.Helpers.Database;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual;

/// <summary>
/// Data Access Object for Infor Visual database connections and queries
/// WARNING: READ-ONLY ACCESS ONLY - NO WRITES PERMITTED
/// </summary>
public class Dao_InforVisualConnection
{
    private readonly string _connectionString;
    private readonly IService_LoggingUtility? _logger;
    private readonly Interface_InforVisualQueryGateway _queries;

    public Dao_InforVisualConnection(
        string connectionString,
        IService_LoggingUtility? logger = null,
        string siteId = "002",
        Interface_InforVisualQueryGateway? queries = null
    )
    {
        ValidateReadOnlyConnection(connectionString);
        _connectionString =
            connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        ArgumentNullException.ThrowIfNull(siteId);
        _logger = logger;
        _queries = queries ?? new Service_InforVisualQueryGateway(connectionString, logger);
    }

    private static void ValidateReadOnlyConnection(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString);

            if (builder.ApplicationIntent != ApplicationIntent.ReadOnly)
            {
                throw new InvalidOperationException(
                    $"CONSTITUTIONAL VIOLATION: Infor Visual DAO requires ApplicationIntent=ReadOnly. "
                        + $"Current connection string ApplicationIntent is '{builder.ApplicationIntent}'."
                );
            }
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(
                "CONSTITUTIONAL VIOLATION: Invalid Infor Visual connection string provided.",
                ex
            );
        }
    }

    #region Connection Management

    /// <summary>
    /// Tests connection to Infor Visual database
    /// </summary>
    public async Task<Model_Dao_Result<bool>> TestConnectionAsync()
    {
        try
        {
            _logger?.LogInfo("Testing Infor Visual connection...");
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            bool isConnected = connection.State == ConnectionState.Open;
            _logger?.LogInfo($"Infor Visual connection test result: {isConnected}");
            return Model_Dao_Result_Factory.Success(isConnected);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Connection test failed: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<bool>(
                $"Connection test failed: {ex.Message}",
                ex
            );
        }
    }

    #endregion

    #region Purchase Order Queries

    /// <summary>
    /// Retrieves PO with all line items and parts
    /// Uses: 01_GetPOWithParts.sql
    /// </summary>
    /// <param name="poNumber"></param>
    public async Task<Model_Dao_Result<List<Model_InforVisualPOLine>>> GetPOWithPartsAsync(
        string poNumber
    )
    {
        try
        {
            _logger?.LogInfo($"Retrieving PO with parts: {poNumber}");
            var rowsResult = await _queries.ReadAsync(
                "receiving_po_with_parts",
                "01_GetPOWithParts.sql",
                new Dictionary<string, object?>
                {
                    ["@PoNumber"] = poNumber,
                },
                new Dictionary<string, object?>
                {
                    ["p_po_number"] = poNumber,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualPOLine>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var poLines = new List<Model_InforVisualPOLine>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                poLines.Add(
                    new Model_InforVisualPOLine
                    {
                        PoNumber = reader["PoNumber"].ToString() ?? string.Empty,
                        PoLine = Convert.ToInt32(reader["PoLine"]),
                        PartNumber = reader["PartNumber"].ToString() ?? string.Empty,
                        PartDescription = reader["PartDescription"].ToString() ?? string.Empty,
                        DefaultLocationId = reader["DefaultLocationId"].ToString() ?? string.Empty,
                        OrderedQty = Convert.ToDecimal(reader["OrderedQty"]),
                        ReceivedQty = Convert.ToDecimal(reader["ReceivedQty"]),
                        RemainingQty = Convert.ToDecimal(reader["RemainingQty"]),
                        UnitOfMeasure = reader["UnitOfMeasure"].ToString() ?? "EA",
                        DueDate = reader["DueDate"] as DateTime?,
                        VendorCode = reader["VendorCode"].ToString() ?? string.Empty,
                        VendorName = reader["VendorName"].ToString() ?? string.Empty,
                        PoStatus = reader["PoStatus"].ToString() ?? string.Empty,
                        SiteId = reader["SiteId"].ToString() ?? "002",
                    }
                );
            }

            _logger?.LogInfo($"Retrieved {poLines.Count} lines for PO {poNumber}");
            return Model_Dao_Result_Factory.Success(poLines);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error retrieving PO {poNumber}: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualPOLine>>(
                $"Error retrieving PO {poNumber}: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Retrieves the PO header plus one row per unique part number on the PO,
    /// with total on-hand quantity (PO site) and current location display.
    /// Uses: 28_GetPOUniquePartsWithOnHand.sql
    /// </summary>
    /// <param name="poNumber"></param>
    public async Task<Model_Dao_Result<List<Model_InforVisualPOUniquePart>>> GetPOUniquePartsWithOnHandAsync(
        string poNumber
    )
    {
        try
        {
            _logger?.LogInfo($"Retrieving unique parts with on-hand for PO: {poNumber}");
            var rowsResult = await _queries.ReadAsync(
                "receiving_po_unique_parts_on_hand",
                "28_GetPOUniquePartsWithOnHand.sql",
                new Dictionary<string, object?>
                {
                    ["@PoNumber"] = poNumber,
                },
                new Dictionary<string, object?>
                {
                    ["p_po_number"] = poNumber,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualPOUniquePart>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var rows = new List<Model_InforVisualPOUniquePart>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                rows.Add(
                    new Model_InforVisualPOUniquePart
                    {
                        PoNumber = reader["PoNumber"].ToString() ?? string.Empty,
                        PoStatus = reader["PoStatus"].ToString() ?? string.Empty,
                        VendorName = reader["VendorName"].ToString() ?? string.Empty,
                        HeaderPromiseDate = reader["HeaderPromiseDate"] as DateTime?,
                        HeaderDesiredReceiveDate = reader["HeaderDesiredRecvDate"] as DateTime?,
                        FreeOnBoard = reader["FreeOnBoard"].ToString() ?? string.Empty,
                        PartNumber = reader["PartNumber"].ToString() ?? string.Empty,
                        PoLineNumber = reader["FirstLineNumber"].ToString() ?? string.Empty,
                        PartDescription = reader["PartDescription"].ToString() ?? string.Empty,
                        OnHandQty = Math.Round(Convert.ToDecimal(reader["OnHandQty"]), 2),
                        RemainingQty = Math.Round(Convert.ToDecimal(reader["RemainingQty"]), 2),
                        LastReceivedDate = reader["LastReceivedDate"] as DateTime?,
                        Location = reader["Location"].ToString() ?? string.Empty,
                    }
                );
            }

            _logger?.LogInfo($"Retrieved {rows.Count} unique parts for PO {poNumber}");
            return Model_Dao_Result_Factory.Success(rows);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error retrieving unique parts for PO {poNumber}: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualPOUniquePart>>(
                $"Error retrieving unique parts for PO {poNumber}: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Validates if a PO number exists
    /// Uses: 02_ValidatePONumber.sql
    /// </summary>
    /// <param name="poNumber"></param>
    public async Task<Model_Dao_Result<bool>> ValidatePoNumberAsync(string poNumber)
    {
        try
        {
            _logger?.LogInfo($"Validating PO number: {poNumber}");
            var rowsResult = await _queries.ReadAsync(
                "receiving_po_exists",
                "02_ValidatePONumber.sql",
                new Dictionary<string, object?> { ["@PoNumber"] = poNumber },
                new Dictionary<string, object?> { ["p_po_number"] = poNumber });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<bool>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }

            var count = rowsResult.Rows.Count > 0
                ? Convert.ToInt32(
                    rowsResult.Rows[0]["POExists"] ?? 0,
                    System.Globalization.CultureInfo.InvariantCulture)
                : 0;
            bool isValid = count > 0;
            _logger?.LogInfo($"PO validation result for {poNumber}: {isValid}");
            return Model_Dao_Result_Factory.Success(isValid);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error validating PO {poNumber}: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<bool>(
                $"Error validating PO {poNumber}: {ex.Message}",
                ex
            );
        }
    }

    #endregion

    #region Receiving Location Reconciliation Queries

    /// <summary>
    /// Retrieves receipt-history and current-inventory evidence used to infer the current
    /// location for a saved receiving row.
    /// Uses: 16_GetReceivingLocationEvidence.sql
    /// </summary>
    /// <param name="poNumber"></param>
    /// <param name="partNumber"></param>
    /// <param name="poLineNumber"></param>
    /// <param name="receivedDate"></param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualLocationEvidence>>
    > GetReceivingLocationEvidenceAsync(
        string poNumber,
        string partNumber,
        string? poLineNumber,
        DateTime? receivedDate
    )
    {
        try
        {
            _logger?.LogInfo(
                $"Retrieving receiving location evidence for PO {poNumber}, part {partNumber}, line {poLineNumber ?? "(any)"}"
            );

            var rowsResult = await _queries.ReadAsync(

                "receiving_location_evidence",

                "16_GetReceivingLocationEvidence.sql",

                new Dictionary<string, object?>

                {

                    ["@PoNumber"] = poNumber,

                    ["@PartId"] = partNumber,

                    ["@PoLineNumber"] = string.IsNullOrWhiteSpace(poLineNumber) ? DBNull.Value : poLineNumber,

                    ["@ReceivedDate"] = receivedDate ?? (object)DBNull.Value,

                },

                new Dictionary<string, object?>

                {

                    ["p_po_number"] = poNumber,

                    ["p_part_id"] = partNumber,

                    ["p_po_line_number"] = string.IsNullOrWhiteSpace(poLineNumber) ? DBNull.Value : poLineNumber,

                    ["p_received_date"] = receivedDate ?? (object)DBNull.Value,

                });

            if (rowsResult.Status != InforVisualQueryStatus.Ok)

            {

                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualLocationEvidence>>(

                    rowsResult.Reason ?? "Infor Visual read failed.");

            }
            var evidenceRows = new List<Model_InforVisualLocationEvidence>();

            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                evidenceRows.Add(
                    new Model_InforVisualLocationEvidence
                    {
                        CurrentWarehouseId =
                            reader["CurrentWarehouseId"].ToString() ?? string.Empty,
                        CurrentLocationId = reader["CurrentLocationId"].ToString() ?? string.Empty,
                        CurrentQuantity =
                            reader["CurrentQuantity"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["CurrentQuantity"]),
                        MatchedTransactionQuantity =
                            reader["MatchedTransactionQuantity"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["MatchedTransactionQuantity"]),
                        MatchedTransactionCount =
                            reader["MatchedTransactionCount"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["MatchedTransactionCount"]),
                        MatchedTransactionDate = reader["MatchedTransactionDate"] as DateTime?,
                        MatchedTransactionUserId =
                            reader["MatchedTransactionUserId"].ToString() ?? string.Empty,
                        MatchedTransactionId =
                            reader["MatchedTransactionId"] == DBNull.Value
                                ? null
                                : Convert.ToInt32(reader["MatchedTransactionId"]),
                        TotalMatchedTransactionQuantity =
                            reader["TotalMatchedTransactionQuantity"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["TotalMatchedTransactionQuantity"]),
                        TotalMatchedTransactionCount =
                            reader["TotalMatchedTransactionCount"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["TotalMatchedTransactionCount"]),
                        ReceiptCount =
                            reader["ReceiptCount"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["ReceiptCount"]),
                        FirstReceivedDate = reader["FirstReceivedDate"] as DateTime?,
                        LastReceivedDate = reader["LastReceivedDate"] as DateTime?,
                        LatestReceiptWarehouseId =
                            reader["LatestReceiptWarehouseId"].ToString() ?? string.Empty,
                        LatestReceiptLocationId =
                            reader["LatestReceiptLocationId"].ToString() ?? string.Empty,
                        LatestReceiptEvidenceDate =
                            reader["LatestReceiptEvidenceDate"] as DateTime?,
                        LatestTransactionWarehouseId =
                            reader["LatestTransactionWarehouseId"].ToString() ?? string.Empty,
                        LatestTransactionLocationId =
                            reader["LatestTransactionLocationId"].ToString() ?? string.Empty,
                        LatestTransactionQuantity =
                            reader["LatestTransactionQuantity"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["LatestTransactionQuantity"]),
                        LatestTransactionDate = reader["LatestTransactionDate"] as DateTime?,
                        LatestTransactionUserId =
                            reader["LatestTransactionUserId"].ToString() ?? string.Empty,
                        LatestTransactionId =
                            reader["LatestTransactionId"] == DBNull.Value
                                ? null
                                : Convert.ToInt32(reader["LatestTransactionId"]),
                        LocationLastActivityDate =
                            reader["LocationLastActivityDate"] as DateTime?,
                    }
                );
            }

            return Model_Dao_Result_Factory.Success(evidenceRows);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error retrieving receiving location evidence for PO {poNumber}, part {partNumber}: {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualLocationEvidence>>(
                $"Error retrieving receiving location evidence: {ex.Message}",
                ex
            );
        }
    }

    #endregion

    #region Part Queries

    /// <summary>
    /// Retrieves part details by part number
    /// Uses: 03_GetPartByNumber.sql
    /// </summary>
    /// <param name="partNumber"></param>
    public async Task<Model_Dao_Result<Model_InforVisualPartInfo?>> GetPartByNumberAsync(
        string partNumber
    )
    {
        try
        {
            _logger?.LogInfo($"Retrieving part by number: {partNumber}");
            var rowsResult = await _queries.ReadAsync(
                "receiving_part_by_number",
                "03_GetPartByNumber.sql",
                new Dictionary<string, object?>
                {
                    ["@PartNumber"] = partNumber,
                },
                new Dictionary<string, object?>
                {
                    ["p_part_number"] = partNumber,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<Model_InforVisualPartInfo?>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            if (await reader.ReadAsync())
            {
                var part = new Model_InforVisualPartInfo
                {
                    PartNumber = reader["PartNumber"].ToString() ?? string.Empty,
                    Description = reader["Description"].ToString() ?? string.Empty,
                    UnitCost =
                        reader["UnitCost"] != DBNull.Value
                            ? Convert.ToDecimal(reader["UnitCost"])
                            : 0,
                    PrimaryUom = reader["PrimaryUom"].ToString() ?? "EA",
                    OnHandQty = Convert.ToDecimal(reader["OnHandQty"]),
                    AllocatedQty = Convert.ToDecimal(reader["AllocatedQty"]),
                    AvailableQty = Convert.ToDecimal(reader["AvailableQty"]),
                    DefaultSite = reader["DefaultSite"].ToString() ?? string.Empty,
                    DefaultLocationId = reader["DefaultLocationId"].ToString() ?? string.Empty,
                    PartStatus = reader["PartStatus"].ToString() ?? string.Empty,
                    ProductLine = reader["ProductLine"].ToString() ?? string.Empty,

                    // USER_8 is the free-form field the receiving label prints as the scrap type. The
                    // column is read defensively so an older database without the select still works.
                    ScrapType = ReadOptionalString(reader, "ScrapType"),
                };
                _logger?.LogInfo($"Found part: {partNumber}");
                return Model_Dao_Result_Factory.Success<Model_InforVisualPartInfo?>(part);
            }

            _logger?.LogWarning($"Part not found: {partNumber}");
            return Model_Dao_Result_Factory.Success<Model_InforVisualPartInfo?>(null);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error retrieving part {partNumber}: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<Model_InforVisualPartInfo?>(
                $"Error retrieving part {partNumber}: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Searches for parts by description pattern
    /// Uses: 04_SearchPartsByDescription.sql
    /// </summary>
    /// <param name="searchTerm"></param>
    /// <param name="maxResults"></param>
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
            var parts = new List<Model_InforVisualPartInfo>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                parts.Add(
                    new Model_InforVisualPartInfo
                    {
                        PartNumber = reader["PartNumber"].ToString() ?? string.Empty,
                        Description = reader["Description"].ToString() ?? string.Empty,
                        UnitCost =
                            reader["UnitCost"] != DBNull.Value
                                ? Convert.ToDecimal(reader["UnitCost"])
                                : 0,
                        PrimaryUom = reader["PrimaryUom"].ToString() ?? "EA",
                        OnHandQty = Convert.ToDecimal(reader["OnHandQty"]),
                        AllocatedQty = Convert.ToDecimal(reader["AllocatedQty"]),
                        AvailableQty = Convert.ToDecimal(reader["AvailableQty"]),
                        DefaultSite = reader["DefaultSite"].ToString() ?? string.Empty,
                        PartStatus = reader["PartStatus"].ToString() ?? string.Empty,
                        ProductLine = reader["ProductLine"].ToString() ?? string.Empty,
                    }
                );
            }

            _logger?.LogInfo($"Found {parts.Count} parts matching '{searchTerm}'");
            return Model_Dao_Result_Factory.Success(parts);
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

    #endregion

    #region Outside Service Queries

    /// <summary>
    /// Retrieves service dispatch history for a given part number.
    /// Uses: 05_GetOutsideServiceHistoryByPart.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="partNumber">The part ID to search for in SERVICE_DISP_LINE.</param>
    public async Task<
        Model_Dao_Result<List<Model_OutsideServiceHistory>>
    > GetOutsideServiceHistoryByPartAsync(string partNumber)
    {
        try
        {
            _logger?.LogInfo($"Querying outside service history for part: {partNumber}");
            var rowsResult = await _queries.ReadAsync(
                "receiving_outside_service_by_part",
                "05_GetOutsideServiceHistoryByPart.sql",
                new Dictionary<string, object?>
                {
                    ["@PartNumber"] = partNumber,
                },
                new Dictionary<string, object?>
                {
                    ["p_part_number"] = partNumber,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_OutsideServiceHistory>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var records = new List<Model_OutsideServiceHistory>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                records.Add(
                    new Model_OutsideServiceHistory
                    {
                        VendorID = reader["VendorID"].ToString() ?? string.Empty,
                        VendorName = reader["VendorName"].ToString() ?? string.Empty,
                        VendorCity = reader["VendorCity"] as string,
                        VendorState = reader["VendorState"] as string,
                        DispatchID = reader["DispatchID"]?.ToString(),
                        DispatchDate = reader["DispatchDate"] as DateTime?,
                        PartNumber = reader["PartNumber"] as string,
                        QuantitySent =
                            reader["QuantitySent"] != DBNull.Value
                                ? Convert.ToDecimal(reader["QuantitySent"])
                                : null,
                        DispatchStatus = reader["DispatchStatus"]?.ToString()?.Trim(),
                    }
                );
            }

            _logger?.LogInfo(
                $"Retrieved {records.Count} outside service records for part {partNumber}"
            );
            return Model_Dao_Result_Factory.Success(records);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error querying outside service history for part {partNumber}: {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<List<Model_OutsideServiceHistory>>(
                $"Error querying outside service history: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Fuzzy search for parts whose ID contains <paramref name="term"/> (LIKE '%term%').
    /// Uses: 06_FuzzySearchPartsByID.sql
    /// </summary>
    /// <param name="term">Partial part ID to search for.</param>
    /// <param name="maxResults">Maximum number of results to return.</param>
    public async Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> FuzzySearchPartsByIdAsync(
        string term,
        int maxResults = 50
    )
    {
        try
        {
            _logger?.LogInfo($"Fuzzy-searching parts by ID: '{term}' (max {maxResults})");
            var rowsResult = await _queries.ReadAsync(
                "receiving_part_id_search",
                "06_FuzzySearchPartsByID.sql",
                new Dictionary<string, object?>
                {
                    ["@Term"] = $"%{term}%",
                    ["@MaxResults"] = maxResults,
                },
                new Dictionary<string, object?>
                {
                    ["p_term"] = $"%{term}%",
                    ["p_max_results"] = maxResults,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var results = new List<Model_FuzzySearchResult>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                var partNumber = reader["PartNumber"].ToString() ?? string.Empty;
                var description = reader["Description"].ToString() ?? string.Empty;
                results.Add(
                    new Model_FuzzySearchResult
                    {
                        Key = partNumber,
                        Label = partNumber,
                        Detail = description,
                    }
                );
            }

            _logger?.LogInfo($"Fuzzy part search found {results.Count} results for '{term}'");
            return Model_Dao_Result_Factory.Success(results);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error fuzzy-searching parts: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                $"Error searching parts: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Returns purchase orders that contain the specified part number.
    /// Uses: 14_FuzzySearchPOsByPart.sql
    /// </summary>
    /// <param name="partId">Exact part ID to search for.</param>
    /// <param name="maxResults">Maximum number of results to return.</param>
    public async Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> GetPurchaseOrdersByPartAsync(
        string partId,
        int maxResults = 50
    )
    {
        try
        {
            _logger?.LogInfo(
                $"Retrieving purchase orders containing part '{partId}' (max {maxResults})"
            );
            var rowsResult = await _queries.ReadAsync(
                "receiving_purchase_orders_by_part",
                "14_FuzzySearchPOsByPart.sql",
                new Dictionary<string, object?>
                {
                    ["@PartId"] = partId,
                    ["@MaxResults"] = maxResults,
                },
                new Dictionary<string, object?>
                {
                    ["p_part_id"] = partId,
                    ["p_max_results"] = maxResults,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var results = new List<Model_FuzzySearchResult>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                var poNumber = reader["PoNumber"].ToString() ?? string.Empty;
                var vendorName = reader["VendorName"].ToString() ?? string.Empty;
                var poStatus = reader["PoStatus"].ToString() ?? string.Empty;

                results.Add(
                    new Model_FuzzySearchResult
                    {
                        Key = poNumber,
                        Label = poNumber,
                        Detail = $"Vendor: {vendorName} | Status: {poStatus}",
                    }
                );
            }

            _logger?.LogInfo($"Found {results.Count} purchase order matches for part '{partId}'");
            return Model_Dao_Result_Factory.Success(results);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error retrieving purchase orders for part '{partId}': {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                $"Error retrieving purchase orders for part: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Searches PO line binary/spec content and related PO line supplemental spec fields.
    /// Uses: 22_SearchPurchaseOrderLineSpecs.sql
    /// </summary>
    /// <param name="normalizedSearchTerm">Uppercased search term with collapsed whitespace.</param>
    /// <param name="searchLike">Contains wildcard pattern for normalized term.</param>
    /// <param name="normalizedWildcard">Ordered-token wildcard pattern (for example %PUR%AIR%CYLINDER%).</param>
    /// <param name="firstTokenLike">Contains wildcard for first token to expand candidate recall.</param>
    /// <param name="maxResults">Maximum number of rows returned by SQL.</param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualPOLineSpecSearchRow>>
    > SearchPurchaseOrderLineSpecsAsync(
        string normalizedSearchTerm,
        string searchLike,
        string normalizedWildcard,
        string firstTokenLike,
        int maxResults = 250,
        string searchMode = "Weighted Ranking",
        string poStatusCodeFilters = ""
    )
    {
        try
        {
            var hasStatusFilter = string.IsNullOrWhiteSpace(poStatusCodeFilters) is false;
            var selectedQueryFile = ResolvePoLineSpecSearchQueryFile(searchMode, hasStatusFilter);
            _logger?.LogInfo(
                $"Searching PO line specs for term '{normalizedSearchTerm}' (max {maxResults}) with script '{selectedQueryFile}' and status codes '{poStatusCodeFilters}'"
            );

            var rowsResult = await _queries.ReadAsync(
                "receiving_po_line_spec_matches",
                selectedQueryFile,
                new Dictionary<string, object?>
                {
                    ["@SearchTerm"] = normalizedSearchTerm,
                    ["@SearchLike"] = searchLike,
                    ["@NormalizedWildcard"] = normalizedWildcard,
                    ["@FirstTokenLike"] = firstTokenLike,
                    ["@MaxResults"] = maxResults,
                    ["@PoStatusCodes"] = string.IsNullOrWhiteSpace(poStatusCodeFilters)
                        ? DBNull.Value
                        : poStatusCodeFilters.Trim().ToUpperInvariant(),
                },
                new Dictionary<string, object?>
                {
                    ["p_search_term"] = normalizedSearchTerm,
                    ["p_search_like"] = searchLike,
                    ["p_normalized_wildcard"] = normalizedWildcard,
                    ["p_first_token_like"] = firstTokenLike,
                    ["p_max_results"] = maxResults,
                    ["p_search_mode"] = searchMode ?? "Weighted Ranking",
                    ["p_po_status_code_filters"] = string.IsNullOrWhiteSpace(poStatusCodeFilters)
                        ? ""
                        : poStatusCodeFilters.Trim().ToUpperInvariant(),
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualPOLineSpecSearchRow>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }

            var rows = new List<Model_InforVisualPOLineSpecSearchRow>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                rows.Add(
                    new Model_InforVisualPOLineSpecSearchRow
                    {
                        PONumber = reader["PONumber"].ToString() ?? string.Empty,
                        POLineNumber =
                            reader["POLineNumber"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["POLineNumber"]),
                        PartId = reader["PartId"].ToString() ?? string.Empty,
                        VendorId = reader["VendorId"].ToString() ?? string.Empty,
                        VendorName = reader["VendorName"].ToString() ?? string.Empty,
                        VendorPartId = reader["VendorPartId"].ToString() ?? string.Empty,
                        QtyOrdered =
                            reader["QtyOrdered"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["QtyOrdered"]),
                        TotalQtyReceived =
                            reader["TotalQtyReceived"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["TotalQtyReceived"]),
                        PoStatus = reader["PoStatus"].ToString() ?? string.Empty,
                        BinaryType = reader["BinaryType"].ToString() ?? string.Empty,
                        SpecText = DecodeSpecText(reader["BinaryBits"]),
                        SupplementalText = reader["SupplementalText"].ToString() ?? string.Empty,
                    }
                );
            }

            return Model_Dao_Result_Factory.Success(rows);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error searching PO line specs: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualPOLineSpecSearchRow>>(
                $"Error searching PO line specs: {ex.Message}",
                ex
            );
        }
    }

    private static string ResolvePoLineSpecSearchQueryFile(string searchMode, bool hasStatusFilter)
    {
        var normalizedMode = searchMode?.Trim() ?? string.Empty;

        if (string.Equals(normalizedMode, "Exact Phrase", StringComparison.OrdinalIgnoreCase))
        {
            return hasStatusFilter
                ? "27_SearchPurchaseOrderLineSpecs_ExactPhrase_StatusFiltered.sql"
                : "26_SearchPurchaseOrderLineSpecs_ExactPhrase.sql";
        }

        if (
            string.Equals(
                normalizedMode,
                "Tokenized Partial",
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            return hasStatusFilter
                ? "25_SearchPurchaseOrderLineSpecs_TokenizedPartial_StatusFiltered.sql"
                : "24_SearchPurchaseOrderLineSpecs_TokenizedPartial.sql";
        }

        return hasStatusFilter
            ? "23_SearchPurchaseOrderLineSpecs_WeightedRanking_StatusFiltered.sql"
            : "22_SearchPurchaseOrderLineSpecs.sql";
    }

    private static string DecodeSpecText(object binaryBits)
    {
        if (binaryBits is not byte[] bytes || bytes.Length == 0)
        {
            return string.Empty;
        }

        try
        {
            // SQL CAST(VARBINARY AS NVARCHAR) semantics are UTF-16 little-endian.
            return Encoding.Unicode.GetString(bytes);
        }
        catch
        {
            // Defensive fallback for unexpected encoding artifacts.
            return Encoding.UTF8.GetString(bytes);
        }
    }

    /// <summary>
    /// Fuzzy search for vendors whose NAME contains <paramref name="term"/> (LIKE '%term%').
    /// Uses: 07_FuzzySearchVendorsByName.sql
    /// </summary>
    /// <param name="term">Partial vendor name to search for.</param>
    /// <param name="maxResults">Maximum number of results to return.</param>
    public async Task<
        Model_Dao_Result<List<Model_FuzzySearchResult>>
    > FuzzySearchVendorsByNameAsync(string term, int maxResults = 50)
    {
        try
        {
            _logger?.LogInfo($"Fuzzy-searching vendors by name: '{term}' (max {maxResults})");
            var rowsResult = await _queries.ReadAsync(
                "receiving_vendor_search",
                "07_FuzzySearchVendorsByName.sql",
                new Dictionary<string, object?>
                {
                    ["@Term"] = $"%{term}%",
                    ["@MaxResults"] = maxResults,
                },
                new Dictionary<string, object?>
                {
                    ["p_term"] = $"%{term}%",
                    ["p_max_results"] = maxResults,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var results = new List<Model_FuzzySearchResult>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                var vendorId = reader["VendorID"].ToString() ?? string.Empty;
                var vendorName = reader["VendorName"].ToString() ?? string.Empty;
                var city = reader["VendorCity"] as string;
                var state = reader["VendorState"] as string;
                var detail = (city, state) switch
                {
                    ({ } c, { } s) when !string.IsNullOrWhiteSpace(c) => $"{c}, {s}",
                    ({ } c, _) when !string.IsNullOrWhiteSpace(c) => c,
                    _ => null,
                };

                results.Add(
                    new Model_FuzzySearchResult
                    {
                        Key = vendorId,
                        Label = vendorName,
                        Detail = detail,
                    }
                );
            }

            _logger?.LogInfo($"Fuzzy vendor search found {results.Count} results for '{term}'");
            return Model_Dao_Result_Factory.Success(results);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error fuzzy-searching vendors: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                $"Error searching vendors: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Fuzzy search for customers whose ID or NAME contains <paramref name="term"/> (LIKE '%term%').
    /// Uses: 21_FuzzySearchCustomersByIdOrName.sql
    /// </summary>
    /// <param name="term">Partial customer ID or customer name to search for.</param>
    /// <param name="maxResults">Maximum number of results to return.</param>
    public async Task<
        Model_Dao_Result<List<Model_FuzzySearchResult>>
    > FuzzySearchCustomersByIdOrNameAsync(string term, int maxResults = 50)
    {
        try
        {
            _logger?.LogInfo(
                $"Fuzzy-searching customers by ID or name: '{term}' (max {maxResults})"
            );
            var rowsResult = await _queries.ReadAsync(
                "receiving_customer_search",
                "21_FuzzySearchCustomersByIdOrName.sql",
                new Dictionary<string, object?>
                {
                    ["@Term"] = $"%{term}%",
                    ["@MaxResults"] = maxResults,
                },
                new Dictionary<string, object?>
                {
                    ["p_term"] = $"%{term}%",
                    ["p_max_results"] = maxResults,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var results = new List<Model_FuzzySearchResult>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                var customerId = reader["CustomerID"].ToString() ?? string.Empty;
                var customerName = reader["CustomerName"].ToString() ?? string.Empty;
                var label = string.IsNullOrWhiteSpace(customerName)
                    ? customerId
                    : $"{customerId} - {customerName}";

                results.Add(
                    new Model_FuzzySearchResult
                    {
                        Key = customerId,
                        Label = label,
                        Detail = string.IsNullOrWhiteSpace(customerName) ? null : customerName,
                    }
                );
            }

            _logger?.LogInfo($"Fuzzy customer search found {results.Count} results for '{term}'");
            return Model_Dao_Result_Factory.Success(results);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error fuzzy-searching customers: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                $"Error searching customers: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Retrieves service dispatch history for a given vendor ID.
    /// Uses: 08_GetOutsideServiceHistoryByVendor.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="vendorId">Vendor ID to filter dispatch records by.</param>
    public async Task<
        Model_Dao_Result<List<Model_OutsideServiceHistory>>
    > GetOutsideServiceHistoryByVendorAsync(string vendorId)
    {
        try
        {
            _logger?.LogInfo($"Querying outside service history for vendor: {vendorId}");
            var rowsResult = await _queries.ReadAsync(
                "receiving_outside_service_by_vendor",
                "08_GetOutsideServiceHistoryByVendor.sql",
                new Dictionary<string, object?>
                {
                    ["@VendorID"] = vendorId,
                },
                new Dictionary<string, object?>
                {
                    ["p_vendor_i_d"] = vendorId,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_OutsideServiceHistory>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var records = new List<Model_OutsideServiceHistory>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                records.Add(
                    new Model_OutsideServiceHistory
                    {
                        VendorID = reader["VendorID"].ToString() ?? string.Empty,
                        VendorName = reader["VendorName"].ToString() ?? string.Empty,
                        VendorCity = reader["VendorCity"] as string,
                        VendorState = reader["VendorState"] as string,
                        DispatchID = reader["DispatchID"]?.ToString(),
                        DispatchDate = reader["DispatchDate"] as DateTime?,
                        PartNumber = reader["PartNumber"] as string,
                        QuantitySent =
                            reader["QuantitySent"] != DBNull.Value
                                ? Convert.ToDecimal(reader["QuantitySent"])
                                : null,
                        DispatchStatus = reader["DispatchStatus"]?.ToString()?.Trim(),
                    }
                );
            }

            _logger?.LogInfo(
                $"Retrieved {records.Count} outside service records for vendor {vendorId}"
            );
            return Model_Dao_Result_Factory.Success(records);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error querying outside service history for vendor {vendorId}: {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<List<Model_OutsideServiceHistory>>(
                $"Error querying outside service history by vendor: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Returns all distinct part numbers serviced by a specific vendor,
    /// along with dispatch count and last dispatch date.
    /// Used to populate the part selection picker after vendor confirmation.
    /// Uses: 09_GetDistinctPartsByVendor.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="vendorId">The vendor ID to query parts for.</param>
    public async Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> GetPartsByVendorAsync(
        string vendorId
    )
    {
        try
        {
            _logger?.LogInfo($"Querying distinct parts for vendor: {vendorId}");
            var rowsResult = await _queries.ReadAsync(
                "receiving_vendor_parts",
                "09_GetDistinctPartsByVendor.sql",
                new Dictionary<string, object?>
                {
                    ["@VendorID"] = vendorId,
                },
                new Dictionary<string, object?>
                {
                    ["p_vendor_i_d"] = vendorId,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var results = new List<Model_FuzzySearchResult>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                var partNumber = reader["PartNumber"].ToString() ?? string.Empty;
                var count = Convert.ToInt32(reader["DispatchCount"]);
                var lastDate = reader["LastDispatchDate"] as DateTime?;
                var detail = lastDate.HasValue
                    ? $"{count} dispatch(es) — last {lastDate.Value:MM/dd/yyyy}"
                    : $"{count} dispatch(es)";

                results.Add(
                    new Model_FuzzySearchResult
                    {
                        Key = partNumber,
                        Label = partNumber,
                        Detail = detail,
                    }
                );
            }

            _logger?.LogInfo($"Retrieved {results.Count} distinct parts for vendor {vendorId}");
            return Model_Dao_Result_Factory.Success(results);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error querying parts for vendor {vendorId}: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                $"Error querying parts for vendor: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Retrieves service dispatch history filtered by both vendor ID and part number.
    /// Uses: 10_GetOutsideServiceByVendorAndPart.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="vendorId">The vendor ID to filter by.</param>
    /// <param name="partNumber">The part number to filter by.</param>
    public async Task<
        Model_Dao_Result<List<Model_OutsideServiceHistory>>
    > GetOutsideServiceHistoryByVendorAndPartAsync(string vendorId, string partNumber)
    {
        try
        {
            _logger?.LogInfo(
                $"Querying outside service history for vendor {vendorId}, part {partNumber}"
            );
            var rowsResult = await _queries.ReadAsync(
                "receiving_outside_service_by_vendor_part",
                "10_GetOutsideServiceByVendorAndPart.sql",
                new Dictionary<string, object?>
                {
                    ["@VendorID"] = vendorId,
                    ["@PartNumber"] = partNumber,
                },
                new Dictionary<string, object?>
                {
                    ["p_vendor_i_d"] = vendorId,
                    ["p_part_number"] = partNumber,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_OutsideServiceHistory>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var records = new List<Model_OutsideServiceHistory>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                records.Add(
                    new Model_OutsideServiceHistory
                    {
                        VendorID = reader["VendorID"].ToString() ?? string.Empty,
                        VendorName = reader["VendorName"].ToString() ?? string.Empty,
                        VendorCity = reader["VendorCity"] as string,
                        VendorState = reader["VendorState"] as string,
                        DispatchID = reader["DispatchID"]?.ToString(),
                        DispatchDate = reader["DispatchDate"] as DateTime?,
                        PartNumber = reader["PartNumber"] as string,
                        QuantitySent =
                            reader["QuantitySent"] != DBNull.Value
                                ? Convert.ToDecimal(reader["QuantitySent"])
                                : null,
                        DispatchStatus = reader["DispatchStatus"]?.ToString()?.Trim(),
                    }
                );
            }

            _logger?.LogInfo(
                $"Retrieved {records.Count} records for vendor {vendorId}, part {partNumber}"
            );
            return Model_Dao_Result_Factory.Success(records);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error querying outside service history for vendor {vendorId}, part {partNumber}: {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<List<Model_OutsideServiceHistory>>(
                $"Error querying outside service history by vendor and part: {ex.Message}",
                ex
            );
        }
    }

    #endregion

    #region Location Queries

    /// <summary>
    /// Fuzzy search for warehouse locations whose ID contains <paramref name="term"/> (LIKE '%term%'),
    /// scoped to <paramref name="warehouseCode"/>.
    /// Uses: 11_FuzzySearchLocationsByWarehouse.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="term">Partial location ID entered by the user.</param>
    /// <param name="warehouseCode">Warehouse to restrict results to (e.g. "002").</param>
    /// <param name="maxResults">Maximum rows to return.</param>
    public async Task<
        Model_Dao_Result<List<Model_FuzzySearchResult>>
    > FuzzySearchLocationsByWarehouseAsync(string term, string warehouseCode, int maxResults = 50)
    {
        try
        {
            var rawTerm = term.Trim();
            var normalizedTerm = rawTerm
                .Replace("-", string.Empty, StringComparison.Ordinal)
                .Replace(" ", string.Empty, StringComparison.Ordinal)
                .ToUpperInvariant();

            _logger?.LogInfo(
                $"Fuzzy-searching locations in warehouse '{warehouseCode}' for term '{term}' (max {maxResults})"
            );
            var rowsResult = await _queries.ReadAsync(
                "receiving_location_search",
                "11_FuzzySearchLocationsByWarehouse.sql",
                new Dictionary<string, object?>
                {
                    ["@Term"] = $"%{rawTerm}%",
                    ["@NormalizedTerm"] = $"%{normalizedTerm}%",
                    ["@WarehouseCode"] = warehouseCode,
                    ["@MaxResults"] = maxResults,
                },
                new Dictionary<string, object?>
                {
                    ["p_term"] = $"%{rawTerm}%",
                    ["p_normalized_term"] = $"%{normalizedTerm}%",
                    ["p_warehouse_code"] = warehouseCode,
                    ["p_max_results"] = maxResults,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var results = new List<Model_FuzzySearchResult>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                var locationId = reader["LocationId"].ToString() ?? string.Empty;
                var description = reader["Description"] as string;
                results.Add(
                    new Model_FuzzySearchResult
                    {
                        Key = locationId,
                        Label = locationId,
                        Detail = description,
                    }
                );
            }

            _logger?.LogInfo(
                $"Fuzzy location search found {results.Count} results for '{term}' in warehouse '{warehouseCode}'"
            );
            return Model_Dao_Result_Factory.Success(results);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error fuzzy-searching locations: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>(
                $"Error searching locations: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Returns every location that actually exists between two inclusive location IDs, ordered
    /// by location ID. Used to expand a typed location range (for example "V-A0-01" to
    /// "V-A0-05") into the real warehouse locations before stock is queried.
    /// Uses: 34_GetLocationsInRange.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="locationIdStart">Inclusive lower bound location ID (e.g. "V-A0-01").</param>
    /// <param name="locationIdEnd">Inclusive upper bound location ID (e.g. "V-A0-05").</param>
    /// <param name="warehouseCode">Warehouse to restrict results to (e.g. "002").</param>
    /// <param name="maxResults">Row cap so an accidentally huge range cannot flood the UI.</param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualLocationRow>>
    > GetLocationsInRangeAsync(
        string locationIdStart,
        string locationIdEnd,
        string warehouseCode,
        int maxResults = 60
    )
    {
        try
        {
            _logger?.LogInfo(
                $"Listing locations between '{locationIdStart}' and '{locationIdEnd}' in warehouse '{warehouseCode}' (max {maxResults})"
            );
            var rowsResult = await _queries.ReadAsync(
                "receiving_locations_in_range",
                "34_GetLocationsInRange.sql",
                new Dictionary<string, object?>
                {
                    ["@LocationIdStart"] = locationIdStart,
                    ["@LocationIdEnd"] = locationIdEnd,
                    ["@WarehouseCode"] = warehouseCode,
                    ["@MaxResults"] = maxResults,
                },
                new Dictionary<string, object?>
                {
                    ["p_location_id_start"] = locationIdStart,
                    ["p_location_id_end"] = locationIdEnd,
                    ["p_warehouse_code"] = warehouseCode,
                    ["p_max_results"] = maxResults,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualLocationRow>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var results = new List<Model_InforVisualLocationRow>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                results.Add(
                    new Model_InforVisualLocationRow
                    {
                        LocationId = reader["LocationId"].ToString() ?? string.Empty,
                        WarehouseCode = reader["WarehouseCode"].ToString() ?? string.Empty,
                        Description = reader["Description"].ToString() ?? string.Empty,
                    }
                );
            }

            _logger?.LogInfo(
                $"Location range '{locationIdStart}'..'{locationIdEnd}' returned {results.Count} location(s)"
            );
            return Model_Dao_Result_Factory.Success(results);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error listing locations in range: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualLocationRow>>(
                $"Error listing locations in range: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Resolves one part's die assignment from Infor Visual.
    /// Uses: 36_GetPartDie.sql
    /// READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="partId">Exact part ID to resolve.</param>
    public async Task<Model_Dao_Result<Model_InforVisualPartDie?>> GetPartDieAsync(string partId)
    {
        try
        {
            _logger?.LogInfo($"Resolving die assignment for part '{partId}'");
            var rowsResult = await _queries.ReadAsync(
                "receiving_part_die",
                "36_GetPartDie.sql",
                new Dictionary<string, object?>
                {
                    ["@PartId"] = partId,
                },
                new Dictionary<string, object?>
                {
                    ["p_part_id"] = partId,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<Model_InforVisualPartDie?>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            if (await reader.ReadAsync())
            {
                var row = new Model_InforVisualPartDie
                {
                    PartNumber = reader["PartNumber"].ToString() ?? string.Empty,
                    DieNumber = reader["DieNumber"].ToString() ?? string.Empty,
                    DieFound =
                        reader["DieFound"] != DBNull.Value
                        && Convert.ToInt32(reader["DieFound"]) != 0,
                    DieLocation = reader["DieLocation"].ToString() ?? string.Empty,
                    DieDescription = reader["DieDescription"].ToString() ?? string.Empty,
                };

                return Model_Dao_Result_Factory.Success<Model_InforVisualPartDie?>(row);
            }

            return Model_Dao_Result_Factory.Success<Model_InforVisualPartDie?>(null);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error resolving die assignment for part '{partId}': {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<Model_InforVisualPartDie?>(
                $"Error resolving die for part {partId}: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Lists every printable part/die pair whose die location falls inside an inclusive location range.
    /// Uses: 37_GetDiesInLocationRange.sql
    /// READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="startLocationId">Inclusive lower bound die location.</param>
    /// <param name="endLocationId">Inclusive upper bound die location.</param>
    /// <param name="warehouseCode">Warehouse to restrict locations to.</param>
    /// <param name="maxResults">Row cap so a wide range cannot flood the UI.</param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualDieLocationRow>>
    > GetDiesInLocationRangeAsync(
        string startLocationId,
        string endLocationId,
        string warehouseCode,
        int maxResults = 1000
    )
    {
        try
        {
            _logger?.LogInfo(
                $"Listing dies in location range '{startLocationId}'..'{endLocationId}' in warehouse '{warehouseCode}' (max {maxResults})"
            );
            var rowsResult = await _queries.ReadAsync(
                "receiving_dies_in_location_range",
                "37_GetDiesInLocationRange.sql",
                new Dictionary<string, object?>
                {
                    ["@StartLocation"] = startLocationId,
                    ["@EndLocation"] = endLocationId,
                    ["@WarehouseCode"] = warehouseCode,
                    ["@MaxResults"] = maxResults,
                },
                new Dictionary<string, object?>
                {
                    ["p_start_location"] = startLocationId,
                    ["p_end_location"] = endLocationId,
                    ["p_warehouse_code"] = warehouseCode,
                    ["p_max_results"] = maxResults,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualDieLocationRow>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var results = new List<Model_InforVisualDieLocationRow>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                results.Add(
                    new Model_InforVisualDieLocationRow
                    {
                        PartNumber = reader["PartNumber"].ToString() ?? string.Empty,
                        DieNumber = reader["DieNumber"].ToString() ?? string.Empty,
                        DieLocation = reader["DieLocation"].ToString() ?? string.Empty,
                        DieDescription = reader["DieDescription"].ToString() ?? string.Empty,
                    }
                );
            }

            return Model_Dao_Result_Factory.Success(results);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error listing dies in location range: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualDieLocationRow>>(
                $"Error listing dies in location range: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Retrieves current positive-quantity warehouse locations for either one exact part or all parts
    /// currently found in the requested warehouse location.
    /// Uses: 18_GetMaterialAvailabilityCurrentStock.sql
    /// </summary>
    /// <param name="locationId"></param>
    /// <param name="partId"></param>
    /// <param name="warehouseCode"></param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualMaterialLocationRow>>
    > GetMaterialAvailabilityCurrentStockAsync(
        string? locationId,
        string? partId,
        string warehouseCode
    )
    {
        try
        {
            var rowsResult = await _queries.ReadAsync(
                "receiving_material_current_stock",
                "18_GetMaterialAvailabilityCurrentStock.sql",
                new Dictionary<string, object?>
                {
                    ["@WarehouseCode"] = warehouseCode,
                    ["@LocationId"] = string.IsNullOrWhiteSpace(locationId) ? DBNull.Value : locationId,
                    ["@PartId"] = string.IsNullOrWhiteSpace(partId) ? DBNull.Value : partId,
                },
                new Dictionary<string, object?>
                {
                    ["p_warehouse_code"] = warehouseCode,
                    ["p_location_id"] = string.IsNullOrWhiteSpace(locationId) ? DBNull.Value : locationId,
                    ["p_part_id"] = string.IsNullOrWhiteSpace(partId) ? DBNull.Value : partId,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualMaterialLocationRow>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var rows = new List<Model_InforVisualMaterialLocationRow>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                rows.Add(
                    new Model_InforVisualMaterialLocationRow
                    {
                        PartId = reader["PartId"].ToString() ?? string.Empty,
                        PartDescription = reader["PartDescription"].ToString() ?? string.Empty,
                        WarehouseCode = reader["WarehouseCode"].ToString() ?? string.Empty,
                        LocationId = reader["LocationId"].ToString() ?? string.Empty,
                        Quantity =
                            reader["Quantity"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["Quantity"]),
                        CommittedQuantity =
                            reader["CommittedQuantity"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["CommittedQuantity"]),
                    }
                );
            }

            return Model_Dao_Result_Factory.Success(rows);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error retrieving material availability current stock: {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualMaterialLocationRow>>(
                $"Error retrieving material availability current stock: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Retrieves active inbound PO-line rows for either one exact part or all parts currently found
    /// in the requested warehouse location.
    /// Uses: 19_GetMaterialAvailabilityIncomingSupply.sql
    /// </summary>
    /// <param name="locationId"></param>
    /// <param name="partId"></param>
    /// <param name="warehouseCode"></param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualIncomingSupplyRow>>
    > GetMaterialAvailabilityIncomingSupplyAsync(
        string? locationId,
        string? partId,
        string warehouseCode
    )
    {
        try
        {
            var rowsResult = await _queries.ReadAsync(
                "receiving_material_incoming_supply",
                "19_GetMaterialAvailabilityIncomingSupply.sql",
                new Dictionary<string, object?>
                {
                    ["@WarehouseCode"] = warehouseCode,
                    ["@LocationId"] = string.IsNullOrWhiteSpace(locationId) ? DBNull.Value : locationId,
                    ["@PartId"] = string.IsNullOrWhiteSpace(partId) ? DBNull.Value : partId,
                },
                new Dictionary<string, object?>
                {
                    ["p_warehouse_code"] = warehouseCode,
                    ["p_location_id"] = string.IsNullOrWhiteSpace(locationId) ? DBNull.Value : locationId,
                    ["p_part_id"] = string.IsNullOrWhiteSpace(partId) ? DBNull.Value : partId,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualIncomingSupplyRow>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var rows = new List<Model_InforVisualIncomingSupplyRow>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                rows.Add(
                    new Model_InforVisualIncomingSupplyRow
                    {
                        PartId = reader["PartId"].ToString() ?? string.Empty,
                        PartDescription = reader["PartDescription"].ToString() ?? string.Empty,
                        WarehouseCode = reader["WarehouseCode"].ToString() ?? string.Empty,
                        PONumber = reader["PONumber"].ToString() ?? string.Empty,
                        POLineNumber = reader["POLineNumber"].ToString() ?? string.Empty,
                        VendorName = reader["VendorName"].ToString() ?? string.Empty,
                        PoStatus = reader["PoStatus"].ToString() ?? string.Empty,
                        OrderedQty =
                            reader["OrderedQty"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["OrderedQty"]),
                        ReceivedQty =
                            reader["ReceivedQty"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["ReceivedQty"]),
                        RemainingQty =
                            reader["RemainingQty"] == DBNull.Value
                                ? 0
                                : Convert.ToDecimal(reader["RemainingQty"]),
                        LineDesiredReceiveDate = reader["LineDesiredReceiveDate"] as DateTime?,
                        LinePromiseDate = reader["LinePromiseDate"] as DateTime?,
                        LinePromiseShipDate = reader["LinePromiseShipDate"] as DateTime?,
                        LineLastReceivedDate = reader["LineLastReceivedDate"] as DateTime?,
                        HeaderPromiseDate = reader["HeaderPromiseDate"] as DateTime?,
                        HeaderPromiseShipDate = reader["HeaderPromiseShipDate"] as DateTime?,
                        HeaderDesiredReceiveDate = reader["HeaderDesiredReceiveDate"] as DateTime?,
                        OrderDate = reader["OrderDate"] as DateTime?,
                        FreeOnBoard = reader["FreeOnBoard"].ToString() ?? string.Empty,
                        IsBlanketOrder =
                            reader["IsBlanketOrder"] != DBNull.Value
                            && Convert.ToBoolean(reader["IsBlanketOrder"]),
                    }
                );
            }

            return Model_Dao_Result_Factory.Success(rows);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error retrieving material availability incoming supply: {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualIncomingSupplyRow>>(
                $"Error retrieving material availability incoming supply: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Retrieves the associated parent/work-order parts that consume the requested component part,
    /// together with the best available next run date.
    /// Uses: 20_GetMaterialAvailabilityAssociatedPartRuns.sql
    /// </summary>
    /// <param name="locationId"></param>
    /// <param name="partId"></param>
    /// <param name="warehouseCode"></param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualAssociatedPartRunRow>>
    > GetMaterialAvailabilityAssociatedPartRunsAsync(
        string? locationId,
        string? partId,
        string warehouseCode
    )
    {
        try
        {
            var rowsResult = await _queries.ReadAsync(
                "receiving_material_associated_part_runs",
                "20_GetMaterialAvailabilityAssociatedPartRuns.sql",
                new Dictionary<string, object?>
                {
                    ["@WarehouseCode"] = warehouseCode,
                    ["@LocationId"] = string.IsNullOrWhiteSpace(locationId) ? DBNull.Value : locationId,
                    ["@PartId"] = string.IsNullOrWhiteSpace(partId) ? DBNull.Value : partId,
                    ["@MaxResults"] = 200,
                },
                new Dictionary<string, object?>
                {
                    ["p_warehouse_code"] = warehouseCode,
                    ["p_location_id"] = string.IsNullOrWhiteSpace(locationId) ? DBNull.Value : locationId,
                    ["p_part_id"] = string.IsNullOrWhiteSpace(partId) ? DBNull.Value : partId,
                    ["p_max_results"] = 200,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualAssociatedPartRunRow>>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }
            var rows = new List<Model_InforVisualAssociatedPartRunRow>();
            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                rows.Add(
                    new Model_InforVisualAssociatedPartRunRow
                    {
                        InputPartNumber = reader["InputPartNumber"].ToString() ?? string.Empty,
                        InputPartDescription =
                            reader["InputPartDescription"].ToString() ?? string.Empty,
                        ComponentPartNumber =
                            reader["ComponentPartNumber"].ToString() ?? string.Empty,
                        AssociatedPartNumber =
                            reader["AssociatedPartNumber"].ToString() ?? string.Empty,
                        AssociatedPartDescription =
                            reader["AssociatedPartDescription"].ToString() ?? string.Empty,
                        NextDueToRunDate = reader["NextDueToRunDate"] as DateTime?,
                        IsFutureOrTodayRun =
                            reader["IsFutureOrTodayRun"] != DBNull.Value
                            && Convert.ToBoolean(reader["IsFutureOrTodayRun"]),
                        IsOpenDemand =
                            reader["IsOpenDemand"] != DBNull.Value
                            && Convert.ToBoolean(reader["IsOpenDemand"]),
                        IsCurrentlyRunning =
                            reader["IsCurrentlyRunning"] != DBNull.Value
                            && Convert.ToBoolean(reader["IsCurrentlyRunning"]),
                        IsPastJob =
                            reader["IsPastJob"] != DBNull.Value
                            && Convert.ToBoolean(reader["IsPastJob"]),
                        NextDueDateSource = reader["NextDueDateSource"].ToString() ?? string.Empty,
                        WorkOrderType = reader["WorkOrderType"].ToString() ?? string.Empty,
                        WorkOrderBaseId = reader["WorkOrderBaseId"].ToString() ?? string.Empty,
                        WorkOrderLotId = reader["WorkOrderLotId"].ToString() ?? string.Empty,
                        WorkOrderSplitId = reader["WorkOrderSplitId"].ToString() ?? string.Empty,
                        WorkOrderSubId = reader["WorkOrderSubId"].ToString() ?? string.Empty,
                        WorkOrderStatusEffectiveDate =
                            reader["WorkOrderStatusEffectiveDate"] as DateTime?,
                        SiteId = reader["SiteId"].ToString() ?? string.Empty,
                        OperationSeqNo =
                            reader["OperationSeqNo"] == DBNull.Value
                                ? null
                                : Convert.ToInt32(reader["OperationSeqNo"]),
                        RequirementPieceNo =
                            reader["RequirementPieceNo"] == DBNull.Value
                                ? null
                                : Convert.ToInt32(reader["RequirementPieceNo"]),
                        WorkOrderStatus = reader["WorkOrderStatus"].ToString() ?? string.Empty,
                        RequirementStatus = reader["RequirementStatus"].ToString() ?? string.Empty,
                        ScheduledStartDate = reader["ScheduledStartDate"] as DateTime?,
                        ScheduledFinishDate = reader["ScheduledFinishDate"] as DateTime?,
                        RequiredDate = reader["RequiredDate"] as DateTime?,
                        QtyPer =
                            reader["QtyPer"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["QtyPer"]),
                        FixedQty =
                            reader["FixedQty"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["FixedQty"]),
                        CalcQty =
                            reader["CalcQty"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["CalcQty"]),
                        IssuedQty =
                            reader["IssuedQty"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["IssuedQty"]),
                        AllocatedQty =
                            reader["AllocatedQty"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["AllocatedQty"]),
                        FulfilledQty =
                            reader["FulfilledQty"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["FulfilledQty"]),
                        UsageUm = reader["UsageUm"].ToString() ?? string.Empty,
                        ScrapPercent =
                            reader["ScrapPercent"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["ScrapPercent"]),
                        OperationType = reader["OperationType"].ToString() ?? string.Empty,
                        ResourceId = reader["ResourceId"].ToString() ?? string.Empty,
                        ServiceId = reader["ServiceId"].ToString() ?? string.Empty,
                        OperationWarehouseId =
                            reader["OperationWarehouseId"].ToString() ?? string.Empty,
                        RunQtyPerCycle =
                            reader["RunQtyPerCycle"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["RunQtyPerCycle"]),
                        SetupHours =
                            reader["SetupHours"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["SetupHours"]),
                        RunHours =
                            reader["RunHours"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["RunHours"]),
                        Dimensions = reader["Dimensions"].ToString() ?? string.Empty,
                        DimensionExpression =
                            reader["DimensionExpression"].ToString() ?? string.Empty,
                        Length =
                            reader["Length"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["Length"]),
                        Width =
                            reader["Width"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["Width"]),
                        Height =
                            reader["Height"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(reader["Height"]),
                        DrawingId = reader["DrawingId"].ToString() ?? string.Empty,
                        DrawingRevision = reader["DrawingRevision"].ToString() ?? string.Empty,
                    }
                );
            }

            return Model_Dao_Result_Factory.Success(rows);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error retrieving material availability associated part runs: {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualAssociatedPartRunRow>>(
                $"Error retrieving material availability associated part runs: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Returns <see langword="true"/> when a <c>PART</c> row with <c>ID = <paramref name="partId"/></c>
    /// exists in Infor Visual.
    /// Uses: 12_ValidatePartExists.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="partId">Exact part ID to check.</param>
    public async Task<Model_Dao_Result<bool>> PartExistsAsync(string partId)
    {
        try
        {
            _logger?.LogInfo($"Checking part existence for '{partId}'");
            var stopwatch = Stopwatch.StartNew();
            var rowsResult = await _queries.ReadAsync(
                "receiving_part_exists",
                "12_ValidatePartExists.sql",
                new Dictionary<string, object?> { ["@PartId"] = partId },
                new Dictionary<string, object?> { ["p_part_id"] = partId });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<bool>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }

            var count = rowsResult.Rows.Count > 0
                ? Convert.ToInt32(
                    rowsResult.Rows[0]["PartExists"] ?? 0,
                    System.Globalization.CultureInfo.InvariantCulture)
                : 0;
            _logger?.LogInfo(
                $"Part existence check for '{partId}' returned {count > 0} in {stopwatch.ElapsedMilliseconds}ms"
            );
            return Model_Dao_Result_Factory.Success(count > 0);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error checking part existence for '{partId}': {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<bool>(
                $"Error checking part existence: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Returns <see langword="true"/> when a <c>LOCATION</c> row with
    /// <c>ID = <paramref name="locationId"/></c> and
    /// <c>WAREHOUSE_ID = <paramref name="warehouseCode"/></c> exists in Infor Visual.
    /// Uses: 13_ValidateLocationExists.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="locationId">Exact location ID to check.</param>
    /// <param name="warehouseCode">Warehouse code that must match (e.g. "002").</param>
    public async Task<Model_Dao_Result<bool>> LocationExistsAsync(
        string locationId,
        string warehouseCode
    )
    {
        try
        {
            _logger?.LogInfo(
                $"Checking location existence for '{locationId}' in warehouse '{warehouseCode}'"
            );
            var stopwatch = Stopwatch.StartNew();
            var rowsResult = await _queries.ReadAsync(
                "receiving_location_exists",
                "13_ValidateLocationExists.sql",
                new Dictionary<string, object?>
                {
                    ["@LocationId"] = locationId,
                    ["@WarehouseCode"] = warehouseCode,
                },
                new Dictionary<string, object?>
                {
                    ["p_location_id"] = locationId,
                    ["p_warehouse_code"] = warehouseCode,
                });
            if (rowsResult.Status != InforVisualQueryStatus.Ok)
            {
                return Model_Dao_Result_Factory.Failure<bool>(
                    rowsResult.Reason ?? "Infor Visual read failed.");
            }

            var count = rowsResult.Rows.Count > 0
                ? Convert.ToInt32(
                    rowsResult.Rows[0]["LocationExists"] ?? 0,
                    System.Globalization.CultureInfo.InvariantCulture)
                : 0;
            _logger?.LogInfo(
                $"Location existence check for '{locationId}' in warehouse '{warehouseCode}' returned {count > 0} in {stopwatch.ElapsedMilliseconds}ms"
            );
            return Model_Dao_Result_Factory.Success(count > 0);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error checking location existence for '{locationId}' in warehouse '{warehouseCode}': {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<bool>(
                $"Error checking location existence: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Returns <see langword="true"/> when an <c>INVENTORY_TRANS</c> row matching a
    /// scanner-emitted inventory transfer (part, source/destination warehouse+location, and
    /// quantity) was recorded at or after <paramref name="afterUtc"/>.
    /// Uses: 28_ScannerTransferTransactionLookup.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="partId">Exact part ID.</param>
    /// <param name="fromWarehouse">Source warehouse code.</param>
    /// <param name="fromLocation">Source location ID.</param>
    /// <param name="toWarehouse">Destination warehouse code.</param>
    /// <param name="toLocation">Destination location ID.</param>
    /// <param name="quantity">Expected transfer quantity (matched on absolute value).</param>
    /// <param name="afterUtc">Only consider transactions recorded at/after this instant.</param>
    public async Task<Model_Dao_Result<bool>> ScannerTransferExistsAsync(
        string partId,
        string fromWarehouse,
        string fromLocation,
        string toWarehouse,
        string toLocation,
        decimal quantity,
        DateTime afterUtc
    )
    {
        try
        {
            _logger?.LogInfo(
                $"Checking for recorded scanner transfer for part '{partId}' after {afterUtc:O}"
            );
            var query = Helper_SqlQueryLoader.LoadAndPrepareQuery(
                "28_ScannerTransferTransactionLookup.sql"
            );

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@PartId", partId);
            command.Parameters.AddWithValue("@FromWarehouse", fromWarehouse);
            command.Parameters.AddWithValue("@FromLocation", fromLocation);
            command.Parameters.AddWithValue("@ToWarehouse", toWarehouse);
            command.Parameters.AddWithValue("@ToLocation", toLocation);
            command.Parameters.AddWithValue("@Quantity", quantity);
            command.Parameters.AddWithValue("@AfterUtc", afterUtc);

            var found = (int)(await command.ExecuteScalarAsync() ?? 0);
            return Model_Dao_Result_Factory.Success(found > 0);
        }
        catch (Exception ex)
        {
            _logger?.LogError(
                $"Error checking for recorded scanner transfer for part '{partId}': {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<bool>(
                $"Error checking for recorded scanner transfer: {ex.Message}",
                ex
            );
        }
    }

    #endregion

    #region Delivery Schedule & Receiving Analytics

    /// <summary>
    /// Returns receiving-schedule grid rows (per PO line) within an optional date
    /// window, applying search, scope, delivery-state, and PO-state filters.
    /// Uses: 29_GetDeliveryScheduleLines.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="filter">Filter/query options (see model for defaults).</param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualDeliveryScheduleLine>>
    > GetDeliveryScheduleLinesAsync(Model_InforVisualDeliveryScheduleFilter filter)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(filter);
            _logger?.LogInfo(
                $"Querying delivery schedule lines (from {filter.FromDate?.ToShortDateString() ?? "-"} "
                    + $"to {filter.ToDate?.ToShortDateString() ?? "-"}, max {filter.MaxResults})"
            );

            var rowsResult = await _queries.ReadAsync(

                "receiving_delivery_schedule_lines",

                "29_GetDeliveryScheduleLines.sql",

                new Dictionary<string, object?>

                {

                    ["@FromDate"] = (object?)filter.FromDate ?? DBNull.Value,

                    ["@ToDate"] = (object?)filter.ToDate ?? DBNull.Value,

                    ["@PartSearch"] = (object?)ToLikePattern(filter.PartSearch) ?? DBNull.Value,

                    ["@PoSearch"] = (object?)ToLikePattern(filter.PoSearch) ?? DBNull.Value,

                    ["@SupplierSearch"] = (object?)ToLikePattern(filter.SupplierSearch) ?? DBNull.Value,

                    ["@CarrierSearch"] = (object?)ToLikePattern(filter.CarrierSearch) ?? DBNull.Value,

                    ["@SearchAll"] = filter.SearchAll,

                    ["@ScopeParts"] = filter.ScopeParts,

                    ["@ScopeCoils"] = filter.ScopeCoils,

                    ["@ScopeFlat"] = filter.ScopeFlat,

                    ["@ScopeOutside"] = filter.ScopeOutside,

                    ["@ScopeUninv"] = filter.ScopeUninventoried,

                    ["@ShowNearFilled"] = filter.ShowNearFilled,

                    ["@NearFillPct"] = Math.Clamp(filter.NearFillPct, 1, 99),

                    ["@ShowOpen"] = filter.ShowOpen,

                    ["@ShowClosed"] = filter.ShowClosed,

                    ["@ShowOnTime"] = filter.ShowOnTime,

                    ["@ShowLate"] = filter.ShowLate,

                    ["@Today"] = filter.Today,

                    ["@MaxResults"] = Math.Max(1, filter.MaxResults),

                },

                new Dictionary<string, object?>

                {

                    ["p_from_date"] = (object?)filter.FromDate ?? DBNull.Value,

                    ["p_to_date"] = (object?)filter.ToDate ?? DBNull.Value,

                    ["p_part_search"] = (object?)ToLikePattern(filter.PartSearch) ?? DBNull.Value,

                    ["p_po_search"] = (object?)ToLikePattern(filter.PoSearch) ?? DBNull.Value,

                    ["p_supplier_search"] = (object?)ToLikePattern(filter.SupplierSearch) ?? DBNull.Value,

                    ["p_carrier_search"] = (object?)ToLikePattern(filter.CarrierSearch) ?? DBNull.Value,

                    ["p_search_all"] = filter.SearchAll,

                    ["p_scope_parts"] = filter.ScopeParts,

                    ["p_scope_coils"] = filter.ScopeCoils,

                    ["p_scope_flat"] = filter.ScopeFlat,

                    ["p_scope_outside"] = filter.ScopeOutside,

                    ["p_scope_uninv"] = filter.ScopeUninventoried,

                    ["p_show_near_filled"] = filter.ShowNearFilled,

                    ["p_near_fill_pct"] = Math.Clamp(filter.NearFillPct, 1, 99),

                    ["p_show_open"] = filter.ShowOpen,

                    ["p_show_closed"] = filter.ShowClosed,

                    ["p_show_on_time"] = filter.ShowOnTime,

                    ["p_show_late"] = filter.ShowLate,

                    ["p_today"] = filter.Today,

                    ["p_max_results"] = Math.Max(1, filter.MaxResults),

                });

            if (rowsResult.Status != InforVisualQueryStatus.Ok)

            {

                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualDeliveryScheduleLine>>(

                    rowsResult.Reason ?? "Infor Visual read failed.");

            }
            var rows = new List<Model_InforVisualDeliveryScheduleLine>();

            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                rows.Add(
                    new Model_InforVisualDeliveryScheduleLine
                    {
                        PoNumber = reader["PoNumber"].ToString() ?? string.Empty,
                        VendorName = reader["VendorName"].ToString() ?? string.Empty,
                        PoDesiredDate = reader["PoDesiredDate"] as DateTime?,
                        PoPromiseDate = reader["PoPromiseDate"] as DateTime?,
                        OrderDate = reader["OrderDate"] as DateTime?,
                        Carrier = reader["Carrier"].ToString() ?? string.Empty,
                        PartNumber = reader["PartNumber"].ToString() ?? string.Empty,
                        OrderQty = Convert.ToDecimal(reader["OrderQty"]),
                        ReceivedQty = Convert.ToDecimal(reader["ReceivedQty"]),
                        RemainingQty = Convert.ToDecimal(reader["RemainingQty"]),
                        LineDesiredDate = reader["LineDesiredDate"] as DateTime?,
                        LinePromiseDate = reader["LinePromiseDate"] as DateTime?,
                        PoStatus = reader["PoStatus"].ToString() ?? string.Empty,
                        LineStatus = reader["LineStatus"].ToString() ?? string.Empty,
                        ReceivedBy = reader["ReceivedBy"].ToString() ?? string.Empty,
                        DueDate = reader["DueDate"] as DateTime?,
                        Category = reader["Category"].ToString() ?? string.Empty,
                        DeliveryState = reader["DeliveryState"].ToString() ?? string.Empty,
                        PoState = reader["PoState"].ToString() ?? string.Empty,
                    }
                );
            }

            _logger?.LogInfo($"Returned {rows.Count} delivery schedule lines.");
            return Model_Dao_Result_Factory.Success(rows);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error querying delivery schedule lines: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualDeliveryScheduleLine>>(
                $"Error querying delivery schedule lines: {ex.Message}",
                ex
            );
        }
    }

    /// <summary>
    /// Returns aggregated receiving-history line counts by date and category
    /// (past received items) for the Receiving Analytics chart.
    /// Uses: 30_GetReceivingAnalyticsHistory.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="filter">Filter/query options (see model for defaults).</param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualReceivingAnalyticsPoint>>
    > GetReceivingAnalyticsHistoryAsync(Model_InforVisualReceivingAnalyticsFilter filter)
    {
        return await QueryReceivingAnalyticsByDateAsync(
            "receiving_analytics_history",
            "30_GetReceivingAnalyticsHistory.sql",
            "receiving history",
            filter
        );
    }

    /// <summary>
    /// Returns aggregated incoming (forecast) line counts by due date and category
    /// (open PO lines) for the Receiving Analytics chart.
    /// Uses: 31_GetReceivingAnalyticsForecast.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="filter">Filter/query options (see model for defaults).</param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualReceivingAnalyticsPoint>>
    > GetReceivingAnalyticsForecastAsync(Model_InforVisualReceivingAnalyticsFilter filter)
    {
        return await QueryReceivingAnalyticsByDateAsync(
            "receiving_analytics_forecast",
            "31_GetReceivingAnalyticsForecast.sql",
            "receiving forecast",
            filter
        );
    }

    /// <summary>
    /// Returns receiving-history line counts at date, category and part grain, so the App Data
    /// coverage panel can be narrowed to the part numbers the receiving app also handles.
    /// Uses: 32_GetReceivingAnalyticsCoverageByPart.sql
    /// ⚠️ READ-ONLY — no writes to Infor Visual.
    /// </summary>
    /// <param name="filter">Filter/query options (see model for defaults).</param>
    public async Task<
        Model_Dao_Result<List<Model_InforVisualReceivingCoveragePoint>>
    > GetReceivingAnalyticsCoverageByPartAsync(Model_InforVisualReceivingAnalyticsFilter filter)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(filter);
            _logger?.LogInfo(
                $"Querying receiving coverage by part (from {filter.FromDate?.ToShortDateString() ?? "-"} "
                    + $"to {filter.ToDate?.ToShortDateString() ?? "-"}, max {filter.MaxResults})"
            );

            var rowsResult = await _queries.ReadAsync(

                "receiving_analytics_coverage",

                "32_GetReceivingAnalyticsCoverageByPart.sql",

                new Dictionary<string, object?>

                {

                    ["@FromDate"] = (object?)filter.FromDate ?? DBNull.Value,

                    ["@ToDate"] = (object?)filter.ToDate ?? DBNull.Value,

                    ["@MaxResults"] = Math.Max(1, filter.MaxResults),

                },

                new Dictionary<string, object?>

                {

                    ["p_from_date"] = (object?)filter.FromDate ?? DBNull.Value,

                    ["p_to_date"] = (object?)filter.ToDate ?? DBNull.Value,

                    ["p_max_results"] = Math.Max(1, filter.MaxResults),

                });

            if (rowsResult.Status != InforVisualQueryStatus.Ok)

            {

                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualReceivingCoveragePoint>>(

                    rowsResult.Reason ?? "Infor Visual read failed.");

            }
            var rows = new List<Model_InforVisualReceivingCoveragePoint>();

            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                rows.Add(
                    new Model_InforVisualReceivingCoveragePoint
                    {
                        ActivityDate = Convert.ToDateTime(reader["ActivityDate"]),
                        Category = reader["Category"].ToString() ?? string.Empty,
                        PartId = reader["PartId"].ToString() ?? string.Empty,
                        LineCount = Convert.ToInt32(reader["LineCount"]),
                    }
                );
            }

            _logger?.LogInfo($"Returned {rows.Count} receiving coverage rows by part.");
            return Model_Dao_Result_Factory.Success(rows);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error querying receiving coverage by part: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<
                List<Model_InforVisualReceivingCoveragePoint>
            >($"Error querying receiving coverage by part: {ex.Message}", ex);
        }
    }

    private async Task<
        Model_Dao_Result<List<Model_InforVisualReceivingAnalyticsPoint>>
    > QueryReceivingAnalyticsByDateAsync(
        string shapeKey,
        string queryFile,
        string label,
        Model_InforVisualReceivingAnalyticsFilter filter
    )
    {
        try
        {
            ArgumentNullException.ThrowIfNull(filter);
            _logger?.LogInfo(
                $"Querying {label} by date (from {filter.FromDate?.ToShortDateString() ?? "-"} "
                    + $"to {filter.ToDate?.ToShortDateString() ?? "-"}, max {filter.MaxResults})"
            );

            var rowsResult = await _queries.ReadAsync(
                shapeKey,
                queryFile,

                new Dictionary<string, object?>

                {

                    ["@FromDate"] = (object?)filter.FromDate ?? DBNull.Value,

                    ["@ToDate"] = (object?)filter.ToDate ?? DBNull.Value,

                    ["@ScopeParts"] = filter.ScopeParts,

                    ["@ScopeCoils"] = filter.ScopeCoils,

                    ["@ScopeFlat"] = filter.ScopeFlat,

                    ["@ScopeOutside"] = filter.ScopeOutside,

                    ["@ScopeUninv"] = filter.ScopeUninventoried,

                    ["@MaxResults"] = Math.Max(1, filter.MaxResults),

                },

                new Dictionary<string, object?>

                {

                    ["p_from_date"] = (object?)filter.FromDate ?? DBNull.Value,

                    ["p_to_date"] = (object?)filter.ToDate ?? DBNull.Value,

                    ["p_scope_parts"] = filter.ScopeParts,

                    ["p_scope_coils"] = filter.ScopeCoils,

                    ["p_scope_flat"] = filter.ScopeFlat,

                    ["p_scope_outside"] = filter.ScopeOutside,

                    ["p_scope_uninv"] = filter.ScopeUninventoried,

                    ["p_max_results"] = Math.Max(1, filter.MaxResults),

                });

            if (rowsResult.Status != InforVisualQueryStatus.Ok)

            {

                return Model_Dao_Result_Factory.Failure<List<Model_InforVisualReceivingAnalyticsPoint>>(

                    rowsResult.Reason ?? "Infor Visual read failed.");

            }
            var rows = new List<Model_InforVisualReceivingAnalyticsPoint>();

            await using var reader = Helper_InforVisualRowData.CreateReader(rowsResult.Rows);

            while (await reader.ReadAsync())
            {
                rows.Add(
                    new Model_InforVisualReceivingAnalyticsPoint
                    {
                        ActivityDate = Convert.ToDateTime(reader["ActivityDate"]),
                        Category = reader["Category"].ToString() ?? string.Empty,
                        LineCount = Convert.ToInt32(reader["LineCount"]),
                    }
                );
            }

            _logger?.LogInfo($"Returned {rows.Count} {label} data points.");
            return Model_Dao_Result_Factory.Success(rows);
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error querying {label} by date: {ex.Message}", ex);
            return Model_Dao_Result_Factory.Failure<List<Model_InforVisualReceivingAnalyticsPoint>>(
                $"Error querying {label} by date: {ex.Message}",
                ex
            );
        }
    }

    private static string? ToLikePattern(string term)
    {
        var trimmed = term?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            return null;
        }

        return $"%{trimmed}%";
    }

    /// <summary>
    /// Reads a column that an older copy of the query may not select, treating a missing column as an
    /// empty value rather than failing the whole part lookup.
    /// </summary>
    /// <param name="reader">The open reader.</param>
    /// <param name="columnName">The column to read.</param>
    /// <returns>The value, or an empty string when the column is absent or null.</returns>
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

    #endregion
}
