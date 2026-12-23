using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.Database;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Data;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Module_Receiving.Services;
/// <summary>
/// Service for saving receiving load data to MySQL database.
/// </summary>
public class Service_MySQL_Receiving : IService_MySQL_Receiving
{
    private const string EditModeOwnershipRestrictionMessage =
        "You can only view, modify, or remove rows that you created. Admin and Developer users have unrestricted Edit Mode access.";
    private const string ReceiptSaveFailureOperatorAction =
        "The receipt could not be confirmed as saved. Select Retry.";
    private const string ReconcileFailureOperatorAction =
        "Could not check the stored receipts. Select Retry.";
    private const string EditBatchFailureOperatorAction =
        "The edit save did not complete. Select Retry.";
    private const int ProbeConnectTimeoutSeconds = 2;

    private static readonly TimeSpan s_connectionProbeTimeout = TimeSpan.FromSeconds(3);

    private readonly string _connectionString;
    private readonly Dao_ReceivingLoad _receivingLoadDao;
    private readonly Dao_ReceivingLabelData _receivingLabelDataDao;
    private readonly Dao_ReceivingNonPOEntry _receivingNonPoEntryDao;
    private readonly IService_LoggingUtility _logger;
    private readonly IService_ErrorHandler? _errorHandler;
    private readonly IService_UserSessionManager? _sessionManager;
    private readonly IService_UserPrivileges? _userPrivileges;
    private readonly IService_Tool_LotMarking? _lotMarking;
    private readonly IService_Tool_WeldedCoils? _weldedCoils;
    private readonly IService_ShipRecToolsSettings? _shipRecToolsSettings;
    private readonly IService_InforVisual? _inforVisual;

    public Service_MySQL_Receiving(
        Dao_ReceivingLoad receivingLoadDao,
        Dao_ReceivingLabelData receivingLabelDataDao,
        Dao_ReceivingNonPOEntry receivingNonPoEntryDao,
        IService_LoggingUtility logger,
        IService_UserSessionManager sessionManager,
        IService_UserPrivileges userPrivileges,
        IService_Tool_LotMarking lotMarking,
        IService_Tool_WeldedCoils weldedCoils,
        IService_ShipRecToolsSettings shipRecToolsSettings,
        IService_InforVisual inforVisual,
        IService_ErrorHandler? errorHandler = null,
        string? connectionString = null
    )
    {
        _connectionString =
            string.IsNullOrWhiteSpace(connectionString)
                ? Helper_Database_Variables.ProductionConnectionString
                : connectionString;
        _receivingLoadDao = receivingLoadDao;
        _receivingLabelDataDao = receivingLabelDataDao;
        _receivingNonPoEntryDao = receivingNonPoEntryDao;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _errorHandler = errorHandler;
        _sessionManager =
            sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _userPrivileges =
            userPrivileges ?? throw new ArgumentNullException(nameof(userPrivileges));
        _lotMarking = lotMarking;
        _weldedCoils = weldedCoils;
        _shipRecToolsSettings = shipRecToolsSettings;
        _inforVisual = inforVisual;
    }

    // Constructor for backward compatibility if needed, but DI should handle it.
    public Service_MySQL_Receiving(string connectionString, IService_LoggingUtility logger)
    {
        _connectionString = connectionString;
        _receivingLoadDao = new Dao_ReceivingLoad(connectionString);
        _receivingLabelDataDao = new Dao_ReceivingLabelData(connectionString);
        _receivingNonPoEntryDao = new Dao_ReceivingNonPOEntry(connectionString);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _errorHandler = null;
        _sessionManager = null;
        _userPrivileges = null;
        _lotMarking = null;
        _weldedCoils = null;
        _shipRecToolsSettings = null;
        _inforVisual = null;
    }

    public async Task<Model_ReceivingReceiptSaveResult> SaveReceivingLoadsAsync(
        List<Model_ReceivingLoad> loads
    )
    {
        if (loads is null || loads.Count == 0)
        {
            return new Model_ReceivingReceiptSaveResult();
        }

        _logger.LogInfo($"Saving {loads.Count} loads to receiving label queue table.");

        await AttachLotMarkingsAsync(loads);

        Model_ReceivingReceiptSaveResult result;

        try
        {
            result = await _receivingLabelDataDao.SaveReceiptsAsync(loads);
        }
        catch (Exception ex)
        {
            var failure = await DescribeFailureAsync(ReceiptSaveFailureOperatorAction, ex);

            return new Model_ReceivingReceiptSaveResult
            {
                IsUncertain = true,
                Failure = failure,
            };
        }

        if (result.HasFailure && result.Failure is not null)
        {
            await LogIncidentAsync(
                result.Failure.IncidentCode,
                $"Receipt save did not confirm {loads.Count} submitted loads.",
                result.IsUncertain
            );
        }

        _logger.LogInfo(
            $"Receipt save finished: {result.InsertedLoadIds.Count} inserted, {result.ReplayedLoadIds.Count} replayed, {result.ConflictedLoadIds.Count} conflicted, {result.UnresolvedMarkingLoadIds.Count} unmarked."
        );

        return result;
    }

    public async Task<Model_ReceivingReceiptSaveResult> ReconcileReceiptsAsync(
        IReadOnlyList<Model_ReceivingLoad> submittedLoads
    )
    {
        ArgumentNullException.ThrowIfNull(submittedLoads);

        if (submittedLoads.Count == 0)
        {
            return new Model_ReceivingReceiptSaveResult();
        }

        var loadIds = submittedLoads
            .Where(load => load is not null && load.LoadID != Guid.Empty)
            .Select(load => load.LoadID)
            .Distinct()
            .ToList();

        var storedResult = await _receivingLabelDataDao.GetReceiptsByLoadIdsAsync(loadIds);
        if (!storedResult.IsSuccess || storedResult.Data is null)
        {
            var failure = await DescribeFailureAsync(
                ReconcileFailureOperatorAction,
                storedResult.Exception,
                storedResult.ErrorMessage
            );

            return new Model_ReceivingReceiptSaveResult
            {
                IsUncertain = true,
                Failure = failure,
            };
        }

        var storedByLoadId = new Dictionary<Guid, Model_ReceivingLoad>();
        foreach (var storedRow in storedResult.Data)
        {
            if (storedRow is not null && storedRow.LoadID != Guid.Empty)
            {
                storedByLoadId.TryAdd(storedRow.LoadID, storedRow);
            }
        }

        var replayed = new List<Guid>();
        var conflicted = new List<Guid>();

        foreach (var submitted in submittedLoads)
        {
            if (
                submitted is null
                || !storedByLoadId.TryGetValue(submitted.LoadID, out var storedMatch)
            )
            {
                continue;
            }

            var comparison = Helper_Receiving_ReceiptReplay.Compare(storedMatch, submitted);
            if (comparison.IsReplay)
            {
                replayed.Add(submitted.LoadID);
            }
            else
            {
                conflicted.Add(submitted.LoadID);
            }
        }

        return new Model_ReceivingReceiptSaveResult
        {
            ReplayedLoadIds = replayed,
            ConflictedLoadIds = conflicted,
        };
    }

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

        if (changedRows.Count == 0 && deletedRows.Count == 0)
        {
            return Model_Dao_Result_Factory.Success(Model_ReceivingEditBatchResult.None);
        }

        try
        {
            var result = await _receivingLoadDao.ApplyEditBatchAsync(
                dataSource,
                changedRows,
                changedFieldsByKey,
                deletedRows
            );

            if (result.IsSuccess && result.Data is not null)
            {
                _logger.LogInfo(
                    $"Edit batch confirmed {result.Data.ConfirmedUpdateCount} updates and {result.Data.ConfirmedDeleteCount} deletions."
                );
                return result;
            }

            var failure = await DescribeFailureAsync(
                EditBatchFailureOperatorAction,
                result.Exception,
                result.ErrorMessage
            );

            return CreateEditBatchFailure(failure);
        }
        catch (Exception ex)
        {
            var failure = await DescribeFailureAsync(EditBatchFailureOperatorAction, ex);
            return CreateEditBatchFailure(failure);
        }
    }

    public async Task<int> UpdateReceivingLoadsAsync(List<Model_ReceivingLoad> loads)
    {
        if (loads == null)
        {
            return 0;
        }

        var accessContext = await GetEditModeAccessContextAsync();
        if (!accessContext.HasContext)
        {
            throw new InvalidOperationException(
                "An active user session is required to update Receiving Edit Mode rows."
            );
        }

        var unauthorizedLoads = GetUnauthorizedLoads(
            loads,
            accessContext.EmployeeNumber,
            accessContext.WindowsUsername,
            accessContext.HasFullAccess
        );
        if (unauthorizedLoads.Count > 0)
        {
            throw new InvalidOperationException(EditModeOwnershipRestrictionMessage);
        }

        _logger.LogInfo($"Updating {loads.Count} loads in database.");

        var result = await _receivingLoadDao.UpdateLoadsAsync(loads);

        if (result.IsSuccess)
        {
            _logger.LogInfo($"Successfully updated {result.Data} loads.");
            return result.Data;
        }

        _logger.LogError($"Failed to update loads: {result.ErrorMessage}", result.Exception);
        throw new InvalidOperationException(result.ErrorMessage, result.Exception);
    }

    public async Task<int> DeleteReceivingLoadsAsync(List<Model_ReceivingLoad> loads)
    {
        if (loads == null)
        {
            return 0;
        }

        var accessContext = await GetEditModeAccessContextAsync();
        if (!accessContext.HasContext)
        {
            throw new InvalidOperationException(
                "An active user session is required to delete Receiving Edit Mode rows."
            );
        }

        var unauthorizedLoads = GetUnauthorizedLoads(
            loads,
            accessContext.EmployeeNumber,
            accessContext.WindowsUsername,
            accessContext.HasFullAccess
        );
        if (unauthorizedLoads.Count > 0)
        {
            throw new InvalidOperationException(EditModeOwnershipRestrictionMessage);
        }

        _logger.LogInfo($"Deleting {loads.Count} loads from database.");

        var result = await _receivingLoadDao.DeleteLoadsAsync(loads);

        if (result.IsSuccess)
        {
            _logger.LogInfo($"Successfully deleted {result.Data} loads.");
            return result.Data;
        }

        _logger.LogError($"Failed to delete loads: {result.ErrorMessage}", result.Exception);
        throw new InvalidOperationException(result.ErrorMessage, result.Exception);
    }

    public async Task<List<Model_ReceivingLoad>> GetReceivingHistoryAsync(
        string partID,
        DateTime startDate,
        DateTime endDate
    )
    {
        var result = await _receivingLoadDao.GetHistoryAsync(partID, startDate, endDate);

        if (result.IsSuccess)
        {
            return result.Data ?? new List<Model_ReceivingLoad>();
        }

        _logger.LogError(
            $"Failed to get receiving history: {result.ErrorMessage}",
            result.Exception
        );
        return new List<Model_ReceivingLoad>();
    }

    public async Task<Model_Dao_Result<List<Model_ReceivingPackageAverage>>> GetPartPackageAveragesAsync()
    {
        var result = await _receivingLoadDao.GetPartPackageAveragesAsync();
        if (!result.IsSuccess)
        {
            _logger.LogError(
                $"Failed to get part package averages: {result.ErrorMessage}",
                result.Exception
            );
        }

        return result;
    }

    public async Task<Model_Dao_Result<List<Model_ReceivingLoad>>> GetAllReceivingLoadsAsync(
        DateTime startDate,
        DateTime endDate
    )
    {
        _logger.LogInfo(
            $"Retrieving all receiving loads from {startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}"
        );

        var result = await _receivingLoadDao.GetAllAsync(startDate, endDate);
        if (!result.IsSuccess)
        {
            _logger.LogError(
                $"Failed to retrieve receiving loads: {result.ErrorMessage}",
                result.Exception
            );
            return result;
        }

        var accessContext = await GetEditModeAccessContextAsync();
        if (!accessContext.HasContext)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_ReceivingLoad>>(
                "An active user session is required to load Receiving Edit Mode history."
            );
        }

        var allLoads = result.Data ?? new List<Model_ReceivingLoad>();
        var visibleLoads = ApplyOwnershipFilter(
            allLoads,
            accessContext.EmployeeNumber,
            accessContext.WindowsUsername,
            accessContext.HasFullAccess
        );

        if (visibleLoads.Count != allLoads.Count)
        {
            _logger.LogInfo(
                $"Filtered {allLoads.Count - visibleLoads.Count} history rows created by other users.",
                nameof(Service_MySQL_Receiving)
            );
        }

        result.Data = visibleLoads;
        _logger.LogInfo($"Retrieved {visibleLoads.Count} receiving loads from database");
        return result;
    }

    public async Task<bool> TestConnectionAsync()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            await LogConnectionFailureAsync(null, "The database connection string is not configured.");
            return false;
        }

        try
        {
            var builder = new MySqlConnectionStringBuilder(_connectionString)
            {
                ConnectionTimeout = ProbeConnectTimeoutSeconds,
                DefaultCommandTimeout = ProbeConnectTimeoutSeconds,
            };

            using var timeoutSource = new CancellationTokenSource(s_connectionProbeTimeout);
            await using var connection = new MySqlConnection(builder.ConnectionString);
            await connection.OpenAsync(timeoutSource.Token);

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            command.CommandTimeout = ProbeConnectTimeoutSeconds;
            await command.ExecuteScalarAsync(timeoutSource.Token);

            return true;
        }
        catch (Exception ex)
        {
            await LogConnectionFailureAsync(ex, "The database did not answer the connection check.");
            return false;
        }
    }

    public async Task<Model_Dao_Result<int>> ClearLabelDataToHistoryAsync(
        string archivedBy,
        int employeeNumber,
        bool clearAllRows
    )
    {
        _logger.LogInfo(
            clearAllRows
                ? $"Clearing all receiving label queue rows to history by user: {archivedBy}"
                : $"Clearing receiving label queue rows for employee {employeeNumber} by user: {archivedBy}"
        );
        var result = await _receivingLabelDataDao.ClearLabelDataToHistoryAsync(
            archivedBy,
            employeeNumber,
            clearAllRows
        );

        if (result.IsSuccess)
        {
            _logger.LogInfo($"Clear Label Data completed. Rows moved: {result.Data}");
        }
        else
        {
            _logger.LogError(
                $"Clear Label Data failed: {result.ErrorMessage}",
                result.Exception
            );
        }

        return result;
    }

    public async Task<Model_Dao_Result<IReadOnlySet<string>>> GetLotMarkingEnabledPartsAsync()
    {
        var enabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (_lotMarking is null)
        {
            return Model_Dao_Result_Factory.Success<IReadOnlySet<string>>(enabled);
        }

        var result = await _lotMarking.GetEnabledPartsAsync();

        if (!result.IsSuccess || result.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<IReadOnlySet<string>>(
                result.ErrorMessage ?? "The lot-marking part list could not be read."
            );
        }

        foreach (var scope in result.Data.Where(scope => scope.IsEnabled))
        {
            var partId = scope.PartId?.Trim();

            if (!string.IsNullOrEmpty(partId))
            {
                enabled.Add(partId);
            }
        }

        return Model_Dao_Result_Factory.Success<IReadOnlySet<string>>(enabled);
    }

    public async Task<Model_Dao_Result<IReadOnlySet<string>>> GetWeldedCoilPartsAsync()
    {
        var welded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (_weldedCoils is null)
        {
            return Model_Dao_Result_Factory.Success<IReadOnlySet<string>>(welded);
        }

        var result = await _weldedCoils.GetAllAsync();

        if (!result.IsSuccess || result.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<IReadOnlySet<string>>(
                result.ErrorMessage ?? "The welded coil list could not be read."
            );
        }

        // An inactive row is a coil the plant no longer welds, so only the active ones claim a weld.
        foreach (var coil in result.Data.Where(coil => coil.IsActive))
        {
            var partId = coil.PartId.Trim();

            if (partId.Length > 0)
            {
                welded.Add(partId);
            }
        }

        return Model_Dao_Result_Factory.Success<IReadOnlySet<string>>(welded);
    }

    public async Task<Model_Dao_Result<List<Model_ReceivingLoad>>> GetCurrentLabelDataAsync()
    {
        _logger.LogInfo("Loading current label data from receiving_label_data queue");
        var result = await _receivingLabelDataDao.GetCurrentLabelDataAsync();
        if (!result.IsSuccess)
        {
            _logger.LogError(
                $"Failed to load current label data: {result.ErrorMessage}",
                result.Exception
            );
            return result;
        }

        var accessContext = await GetEditModeAccessContextAsync();
        if (!accessContext.HasContext)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_ReceivingLoad>>(
                "An active user session is required to load Current Labels in Receiving Edit Mode."
            );
        }

        var allLoads = result.Data ?? new List<Model_ReceivingLoad>();
        var visibleLoads = ApplyOwnershipFilter(
            allLoads,
            accessContext.EmployeeNumber,
            accessContext.WindowsUsername,
            accessContext.HasFullAccess
        );

        if (visibleLoads.Count != allLoads.Count)
        {
            _logger.LogInfo(
                $"Filtered {allLoads.Count - visibleLoads.Count} current-label rows created by other users.",
                nameof(Service_MySQL_Receiving)
            );
        }

        result.Data = visibleLoads;
        _logger.LogInfo($"Loaded {visibleLoads.Count} rows from current label queue");
        return result;
    }

    public async Task<bool> HasActiveLabelDataAsync()
    {
        _logger.LogInfo("Checking whether receiving_label_data contains any rows");
        var result = await _receivingLabelDataDao.GetCurrentLabelDataAsync();

        if (!result.IsSuccess)
        {
            _logger.LogError(
                $"Failed to check receiving label data availability: {result.ErrorMessage}",
                result.Exception
            );
            return false;
        }

        return (result.Data?.Count ?? 0) > 0;
    }

    public async Task<int> UpdateCurrentLabelDataAsync(List<Model_ReceivingLoad> loads)
    {
        if (loads == null)
        {
            return 0;
        }

        var accessContext = await GetEditModeAccessContextAsync();
        if (!accessContext.HasContext)
        {
            throw new InvalidOperationException(
                "An active user session is required to update Current Labels in Receiving Edit Mode."
            );
        }

        var unauthorizedLoads = GetUnauthorizedLoads(
            loads,
            accessContext.EmployeeNumber,
            accessContext.WindowsUsername,
            accessContext.HasFullAccess
        );
        if (unauthorizedLoads.Count > 0)
        {
            throw new InvalidOperationException(EditModeOwnershipRestrictionMessage);
        }

        _logger.LogInfo($"Updating {loads.Count} rows in receiving_label_data");
        var result = await _receivingLabelDataDao.UpdateCurrentLabelDataAsync(loads);

        if (result.IsSuccess)
        {
            _logger.LogInfo($"Successfully updated {result.Data} label data rows");
            return result.Data;
        }

        _logger.LogError(
            $"Failed to update label data: {result.ErrorMessage}",
            result.Exception
        );
        throw new InvalidOperationException(result.ErrorMessage, result.Exception);
    }

    public async Task<int> DeleteCurrentLabelDataAsync(List<Model_ReceivingLoad> loads)
    {
        if (loads == null)
        {
            return 0;
        }

        var accessContext = await GetEditModeAccessContextAsync();
        if (!accessContext.HasContext)
        {
            throw new InvalidOperationException(
                "An active user session is required to delete Current Labels in Receiving Edit Mode."
            );
        }

        var unauthorizedLoads = GetUnauthorizedLoads(
            loads,
            accessContext.EmployeeNumber,
            accessContext.WindowsUsername,
            accessContext.HasFullAccess
        );
        if (unauthorizedLoads.Count > 0)
        {
            throw new InvalidOperationException(EditModeOwnershipRestrictionMessage);
        }

        _logger.LogInfo($"Deleting {loads.Count} rows from receiving_label_data");
        var result = await _receivingLabelDataDao.DeleteCurrentLabelDataAsync(loads);

        if (result.IsSuccess)
        {
            _logger.LogInfo($"Successfully deleted {result.Data} label data rows");
            return result.Data;
        }

        _logger.LogError(
            $"Failed to delete label data: {result.ErrorMessage}",
            result.Exception
        );
        throw new InvalidOperationException(result.ErrorMessage, result.Exception);
    }

    public async Task<Model_Dao_Result<List<Model_ReceivingNonPOEntry>>> GetNonPOEntriesAsync()
    {
        return await _receivingNonPoEntryDao.GetAllAsync();
    }

    public async Task<Model_Dao_Result> SaveNonPOEntryAsync(string value, string createdBy)
    {
        return await _receivingNonPoEntryDao.UpsertAsync(value, createdBy);
    }

    public async Task<Model_Dao_Result> DeleteNonPOEntryAsync(int id)
    {
        return await _receivingNonPoEntryDao.DeleteAsync(id);
    }

    public async Task<Model_Dao_Result<string?>> GetNonPOPartDefaultAsync(string partId)
    {
        return await _receivingNonPoEntryDao.GetPartDefaultAsync(partId);
    }

    public async Task<Model_Dao_Result> SaveNonPOPartDefaultAsync(
        string partId,
        string value,
        string updatedBy
    )
    {
        return await _receivingNonPoEntryDao.UpsertPartDefaultAsync(partId, value, updatedBy);
    }

    public async Task<Model_Dao_Result<int>> InsertFromHistoryAsync(int historyId)
    {
        var currentUser = _sessionManager?.CurrentSession?.User;
        var queuedBy = currentUser?.WindowsUsername ?? "SYSTEM";
        var employeeNumber = currentUser?.EmployeeNumber ?? 0;

        _logger.LogInfo($"Queuing history record {historyId} for reprint by {queuedBy}");
        return await _receivingLabelDataDao.InsertFromHistoryAsync(
            historyId,
            queuedBy,
            employeeNumber
        );
    }

    public async Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> GetReprintHistoryAsync(
        Model_ReprintHistoryFilter filter
    )
    {
        return await _receivingLoadDao.GetReprintHistoryAsync(filter);
    }

    /// <summary>
    /// Resolves the lot marking for every load that carries a heat number and copies the codes
    /// onto the load, so the queue row is written against a lot that already has its marking.
    /// </summary>
    /// <remarks>
    /// A marking is chosen once per lot and then copied verbatim, so nothing here recomputes a
    /// marking that already exists. Every expected outcome - no heat number, no part number,
    /// feature switched off, part not on the enabled list, unresolvable supplier - leaves the
    /// load untouched, and a failure to reach the ledger is logged rather than thrown, because a
    /// marking must never stop a receipt from being saved.
    /// </remarks>
    private async Task AttachLotMarkingsAsync(List<Model_ReceivingLoad> loads)
    {
        if (_lotMarking is null || _shipRecToolsSettings is null)
        {
            return;
        }

        try
        {
            if (!await _shipRecToolsSettings.GetLotMarkingEnabledAsync())
            {
                return;
            }

            var markableLoads = loads
                .Where(load => !Helper_LotNumberNormalizer.IsBlank(load.HeatLotNumber))
                .ToList();
            if (markableLoads.Count == 0)
            {
                return;
            }

            var policy = await _shipRecToolsSettings.GetLotMarkingCollisionPolicyAsync();
            var supplierKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var load in markableLoads)
            {
                var supplierKey = await ResolveSupplierKeyAsync(load.PoVendor, supplierKeys);
                var resolved = await _lotMarking.ResolveMarkingAsync(
                    load.HeatLotNumber,
                    load.PartID,
                    supplierKey,
                    policy,
                    load.PoVendor
                );

                if (!resolved.IsSuccess)
                {
                    _logger.LogWarning(
                        $"Lot marking resolution failed for heat '{load.HeatLotNumber}': {resolved.ErrorMessage}",
                        nameof(Service_MySQL_Receiving)
                    );
                    continue;
                }

                // Null data means the lot needs no marking: the part is not on the enabled list,
                // or the receipt carries nothing the ledger can key on.
                if (resolved.Data is null)
                {
                    continue;
                }

                load.HeatShapeCode = resolved.Data.ShapeCode;
                load.HeatColorCode = resolved.Data.ColorCode;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Lot marking resolution failed. The receipt will be saved without markings.",
                ex,
                nameof(Service_MySQL_Receiving)
            );
        }
    }

    private async Task<Model_ReceivingIncidentResult> DescribeFailureAsync(
        string operatorAction,
        Exception? exception = null,
        string? detail = null,
        bool canRetry = true
    )
    {
        if (_errorHandler is not null)
        {
            return await Helper_Receiving_OperatorMessage.DescribeFailureAsync(
                _errorHandler,
                operatorAction,
                exception,
                canRetry,
                detail
            );
        }

        var incidentCode = Helper_Receiving_OperatorMessage.CreateIncidentCode();
        var original = !string.IsNullOrWhiteSpace(detail) ? detail.Trim() : exception?.Message;
        var entry = string.IsNullOrEmpty(original)
            ? $"Incident {incidentCode}: {operatorAction}"
            : $"Incident {incidentCode}: {operatorAction} | {original}";
        _logger.LogError(entry, exception, nameof(Service_MySQL_Receiving));

        return new Model_ReceivingIncidentResult
        {
            IncidentCode = incidentCode,
            OperatorMessage = Helper_Receiving_OperatorMessage.BuildOperatorMessage(
                operatorAction,
                incidentCode
            ),
            CanRetry = canRetry,
        };
    }

    private async Task LogIncidentAsync(string incidentCode, string detail, bool isUncertain)
    {
        var entry = $"Incident {incidentCode}: {detail} Uncertain: {isUncertain}.";

        if (_errorHandler is not null)
        {
            await _errorHandler.LogErrorAsync(entry, Enum_ErrorSeverity.Error);
            return;
        }

        _logger.LogError(entry, null, nameof(Service_MySQL_Receiving));
    }

    private async Task LogConnectionFailureAsync(Exception? exception, string summary)
    {
        var detail = exception is null
            ? summary
            : $"{summary} {exception.GetType().Name}: {exception.Message}";

        if (_errorHandler is not null)
        {
            await _errorHandler.LogErrorAsync(detail, Enum_ErrorSeverity.Error, exception);
            return;
        }

        _logger.LogError(detail, exception, nameof(Service_MySQL_Receiving));
    }

    private static Model_Dao_Result<Model_ReceivingEditBatchResult> CreateEditBatchFailure(
        Model_ReceivingIncidentResult failure
    )
    {
        var result = Model_Dao_Result_Factory.Failure<Model_ReceivingEditBatchResult>(
            failure.OperatorMessage
        );
        result.Data = Model_ReceivingEditBatchResult.None;
        return result;
    }

    /// <summary>
    /// Returns the supplier group a lot is keyed on: the official supplier id when the Infor
    /// Visual vendor lookup returns exactly one match, the normalized supplier name otherwise,
    /// and the shared no-supplier group when the receipt names no supplier at all.
    /// </summary>
    /// <param name="resolvedKeys">
    /// Caller-owned cache for one save, so a batch of loads from one vendor looks the vendor up
    /// once rather than once per load.
    /// </param>
    private async Task<string> ResolveSupplierKeyAsync(
        string? supplierName,
        Dictionary<string, string> resolvedKeys
    )
    {
        var cacheKey = supplierName ?? string.Empty;
        if (resolvedKeys.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var supplierKey = Helper_LotMarkingResolver.NormalizeSupplier(supplierName);

        if (_inforVisual is not null && !string.IsNullOrWhiteSpace(supplierName))
        {
            var matches = await _inforVisual.FuzzySearchVendorsAsync(supplierName.Trim());

            // Only an unambiguous match is trusted with the id. Anything else - no match, or
            // several vendors sharing the name - keeps the name so lots still group by supplier.
            if (matches.IsSuccess && matches.Data is { Count: 1 })
            {
                supplierKey = Helper_LotMarkingResolver.NormalizeSupplier(matches.Data[0].Key);
            }
        }

        resolvedKeys[cacheKey] = supplierKey;
        return supplierKey;
    }

    private async Task<(
        bool HasContext,
        int EmployeeNumber,
        string? WindowsUsername,
        bool HasFullAccess
    )> GetEditModeAccessContextAsync()
    {
        var currentUser = _sessionManager?.CurrentSession?.User;
        if (currentUser == null || currentUser.EmployeeNumber <= 0)
        {
            return (false, 0, null, false);
        }

        if (_userPrivileges != null)
        {
            if (
                !_userPrivileges.IsInitialized
                || _userPrivileges.CurrentUserId != currentUser.EmployeeNumber
            )
            {
                var initializeResult = await _userPrivileges.InitializeAsync(
                    currentUser.EmployeeNumber
                );
                if (!initializeResult.Success)
                {
                    _logger.LogWarning(
                        initializeResult.ErrorMessage
                            ?? "Failed to initialize current user privileges for edit mode.",
                        nameof(Service_MySQL_Receiving)
                    );
                }
            }

            return (
                true,
                currentUser.EmployeeNumber,
                currentUser.WindowsUsername,
                _userPrivileges.IsInitialized
                    && _userPrivileges.CurrentUserId == currentUser.EmployeeNumber
                    && _userPrivileges.HasAnyRole("Admin", "Developer")
            );
        }

        return (true, currentUser.EmployeeNumber, currentUser.WindowsUsername, false);
    }

    private static List<Model_ReceivingLoad> ApplyOwnershipFilter(
        IEnumerable<Model_ReceivingLoad> loads,
        int employeeNumber,
        string? windowsUsername,
        bool hasFullAccess
    )
    {
        var sourceLoads = loads?.ToList() ?? new List<Model_ReceivingLoad>();
        if (hasFullAccess)
        {
            return sourceLoads;
        }

        return sourceLoads
            .Where(load => IsLoadOwnedByCurrentUser(load, employeeNumber, windowsUsername))
            .ToList();
    }

    private static List<Model_ReceivingLoad> GetUnauthorizedLoads(
        IEnumerable<Model_ReceivingLoad> loads,
        int employeeNumber,
        string? windowsUsername,
        bool hasFullAccess
    )
    {
        if (hasFullAccess)
        {
            return new List<Model_ReceivingLoad>();
        }

        return (loads ?? Enumerable.Empty<Model_ReceivingLoad>())
            .Where(load => !IsLoadOwnedByCurrentUser(load, employeeNumber, windowsUsername))
            .ToList();
    }

    private static bool IsLoadOwnedByCurrentUser(
        Model_ReceivingLoad load,
        int employeeNumber,
        string? windowsUsername
    )
    {
        if (load == null)
        {
            return false;
        }

        if (
            employeeNumber > 0
            && load.EmployeeNumber > 0
            && load.EmployeeNumber == employeeNumber
        )
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(windowsUsername)
            && !string.IsNullOrWhiteSpace(load.UserId)
            && string.Equals(load.UserId, windowsUsername, StringComparison.OrdinalIgnoreCase);
    }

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
    ) => _receivingLoadDao.GetMasterLabelHistoryAsync(from, to, partId);

    /// <summary>
    /// Lists the distinct part numbers held by the live queue and the archive for a date range.
    /// </summary>
    /// <param name="from">First day to include.</param>
    /// <param name="to">Last day to include.</param>
    /// <returns>The distinct part numbers, or the failure that stopped the read.</returns>
    public Task<Model_Dao_Result<List<string>>> GetMasterLabelPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    ) => _receivingLoadDao.GetMasterLabelPartSuggestionsAsync(from, to);
}
