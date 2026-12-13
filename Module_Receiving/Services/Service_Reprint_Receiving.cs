using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.Reprint;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Enums;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;

namespace MTM_Receiving_Application.Module_Receiving.Services;

/// <summary>
/// Receiving implementation of the reprint contract used by the Reprint Labels page.
/// </summary>
public class Service_Reprint_Receiving : IService_Reprint_Receiving
{
    private readonly IService_MySQL_Receiving _receivingService;
    private readonly IService_LoggingUtility _logger;
    private readonly IService_Tool_LotMarking? _lotMarking;
    private readonly IService_ShipRecToolsSettings? _shipRecToolsSettings;
    private readonly IService_InforVisual? _inforVisual;

    public Service_Reprint_Receiving(
        IService_MySQL_Receiving receivingService,
        IService_LoggingUtility logger,
        IService_Tool_LotMarking? lotMarking = null,
        IService_ShipRecToolsSettings? shipRecToolsSettings = null,
        IService_InforVisual? inforVisual = null
    )
    {
        _receivingService =
            receivingService ?? throw new ArgumentNullException(nameof(receivingService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _lotMarking = lotMarking;
        _shipRecToolsSettings = shipRecToolsSettings;
        _inforVisual = inforVisual;
    }

    public Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> GetReprintHistoryAsync(
        Model_ReprintHistoryFilter filter
    ) => _receivingService.GetReprintHistoryAsync(filter);

    public async Task<Model_Dao_Result<Model_ReprintBatchResult>> ReprintAsync(
        IReadOnlyList<string> historyIds
    )
    {
        var result = new Model_ReprintBatchResult();

        // The queue is read before the batch so the rows it adds are the only ones considered for a
        // marking push afterwards. A read that fails is not a reason to refuse the reprint: the rows
        // are still copied, they are simply copied without a resolved marking.
        var alreadyQueued =
            _lotMarking is not null && _shipRecToolsSettings is not null
                ? await ReadQueuedLoadIdsAsync()
                : null;

        foreach (var historyId in historyIds.Distinct())
        {
            if (!int.TryParse(historyId, out var id))
            {
                result.Failed.Add(historyId);
                continue;
            }

            var daoResult = await _receivingService.InsertFromHistoryAsync(id);
            Helper_ReprintBatch.Categorize(result, historyId, daoResult);
        }

        if (result.QueuedCount > 0 && alreadyQueued is not null)
        {
            await PushLotMarkingsOntoNewQueueRowsAsync(alreadyQueued);
        }

        _logger.LogInfo(
            $"Receiving reprint batch: {result.QueuedCount} queued, {result.AlreadyQueuedCount} already queued, {result.FailedCount} failed"
        );
        return Model_Dao_Result_Factory.Success(result);
    }

    /// <summary>The active queue's load ids, or null when the queue cannot be read.</summary>
    private async Task<HashSet<Guid>?> ReadQueuedLoadIdsAsync()
    {
        var queued = await _receivingService.GetCurrentLabelDataAsync();

        if (!queued.IsSuccess || queued.Data is null)
        {
            _logger.LogWarning(
                $"The label queue could not be read before the reprint, so reprinted rows keep the marking their history row carries: {queued.ErrorMessage}",
                nameof(Service_Reprint_Receiving)
            );
            return null;
        }

        return queued.Data.Select(load => load.LoadID).ToHashSet();
    }

    /// <summary>
    /// Gives every row this batch queued the marking recorded for its lot, because a history row
    /// written before markings existed carries none and would otherwise reprint unmarked.
    /// </summary>
    /// <remarks>
    /// Only a part on the enabled list receives a marking, and only when the feature is switched on,
    /// which is the same gate the receiving save path applies. A row that already carries a marking
    /// keeps it: a marking is copied verbatim and never recomputed. The history row is only read, so
    /// the receipt it came from is left exactly as it was.
    /// </remarks>
    private async Task PushLotMarkingsOntoNewQueueRowsAsync(IReadOnlySet<Guid> alreadyQueued)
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

            var queued = await _receivingService.GetCurrentLabelDataAsync();

            if (!queued.IsSuccess || queued.Data is null)
            {
                _logger.LogWarning(
                    $"The label queue could not be read after the reprint, so the reprinted rows keep the marking their history row carries: {queued.ErrorMessage}",
                    nameof(Service_Reprint_Receiving)
                );
                return;
            }

            var newRows = queued
                .Data.Where(load => load.IsReprint && !alreadyQueued.Contains(load.LoadID))
                .ToList();

            if (newRows.Count == 0)
            {
                return;
            }

            var enabledParts = await GetEnabledLotMarkingPartsAsync();

            if (enabledParts.Count == 0)
            {
                return;
            }

            var policy = await _shipRecToolsSettings.GetLotMarkingCollisionPolicyAsync();
            var supplierKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in newRows)
            {
                await PushLotMarkingOntoQueueRowAsync(row, enabledParts, policy, supplierKeys);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "The reprinted rows were queued but their lot markings could not be resolved.",
                ex,
                nameof(Service_Reprint_Receiving)
            );
        }
    }

    /// <summary>Writes one queued row's lot marking, when that row is allowed to carry one.</summary>
    private async Task PushLotMarkingOntoQueueRowAsync(
        Model_ReceivingLoad row,
        IReadOnlySet<string> enabledParts,
        Enum_LotMarkingCollisionPolicy policy,
        Dictionary<string, string> supplierKeys
    )
    {
        if (_lotMarking is null)
        {
            return;
        }

        if (
            row.LoadID == Guid.Empty
            || string.IsNullOrWhiteSpace(row.PartID)
            || !enabledParts.Contains(row.PartID.Trim())
            || Helper_LotNumberNormalizer.IsBlank(row.HeatLotNumber)
            || !string.IsNullOrWhiteSpace(row.HeatShapeCode)
            || !string.IsNullOrWhiteSpace(row.HeatColorCode)
        )
        {
            return;
        }

        var supplierKey = await ResolveSupplierKeyAsync(row.PoVendor, supplierKeys);
        var resolved = await _lotMarking.ResolveMarkingAsync(
            row.HeatLotNumber,
            row.PartID,
            supplierKey,
            policy,
            row.PoVendor
        );

        if (!resolved.IsSuccess || resolved.Data is null)
        {
            if (!resolved.IsSuccess)
            {
                _logger.LogWarning(
                    $"The lot marking for reprinted load '{row.LoadID}' could not be resolved: {resolved.ErrorMessage}",
                    nameof(Service_Reprint_Receiving)
                );
            }

            return;
        }

        var applied = await _lotMarking.ApplyMarkingToQueueRowAsync(
            row.LoadID.ToString(),
            resolved.Data.ShapeCode,
            resolved.Data.ColorCode
        );

        if (!applied.IsSuccess)
        {
            _logger.LogWarning(
                $"The lot marking could not be written onto reprinted load '{row.LoadID}': {applied.ErrorMessage}",
                nameof(Service_Reprint_Receiving)
            );
        }
    }

    /// <summary>
    /// The supplier group a lot is keyed on, resolved the same way the receiving save path resolves
    /// it: the official supplier id when one vendor matches unambiguously, the normalized name
    /// otherwise, so a reprinted row finds the marking its lot was already given.
    /// </summary>
    private async Task<string> ResolveSupplierKeyAsync(
        string? supplierName,
        Dictionary<string, string> supplierKeys
    )
    {
        var cacheKey = supplierName ?? string.Empty;

        if (supplierKeys.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var supplierKey = Helper_LotMarkingResolver.NormalizeSupplier(supplierName);

        if (_inforVisual is not null && !string.IsNullOrWhiteSpace(supplierName))
        {
            var matches = await _inforVisual.FuzzySearchVendorsAsync(supplierName.Trim());

            if (matches.IsSuccess && matches.Data is { Count: 1 })
            {
                supplierKey = Helper_LotMarkingResolver.NormalizeSupplier(matches.Data[0].Key);
            }
        }

        supplierKeys[cacheKey] = supplierKey;
        return supplierKey;
    }

    public Task<Model_Dao_Result<List<Model_ReceivingLoad>>> GetQueuedLabelsAsync() =>
        _receivingService.GetCurrentLabelDataAsync();

    /// <inheritdoc />
    public async Task<IReadOnlySet<string>> GetEnabledLotMarkingPartsAsync()
    {
        var result = await _receivingService.GetLotMarkingEnabledPartsAsync();

        if (result.IsSuccess && result.Data is not null)
        {
            return result.Data;
        }

        _logger.LogWarning(
            $"The lot-marking enabled part list could not be read, so reprinted tags print the markings their rows carry: {result.ErrorMessage}",
            nameof(Service_Reprint_Receiving)
        );

        return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <inheritdoc />
    public async Task<IReadOnlySet<string>> GetWeldedCoilPartsAsync()
    {
        var result = await _receivingService.GetWeldedCoilPartsAsync();

        if (result is { IsSuccess: true, Data: not null })
        {
            return result.Data;
        }

        _logger.LogWarning(
            "The welded coil list could not be read, so reprinted tags print the company logo.",
            nameof(Service_Reprint_Receiving)
        );

        return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }
}
