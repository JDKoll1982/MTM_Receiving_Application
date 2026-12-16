using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Services;

/// <summary>
/// Reads per-part load/skid averages and turns them into the remaining-package estimates shown on
/// the part selection, receiver table, and review surfaces.
/// </summary>
public class Service_ReceivingPackageEstimate : IService_ReceivingPackageEstimate
{
    private readonly IService_MySQL_Receiving _mysqlReceiving;
    private readonly IService_LoggingUtility _logger;

    public Service_ReceivingPackageEstimate(
        IService_MySQL_Receiving mysqlReceiving,
        IService_LoggingUtility logger
    )
    {
        _mysqlReceiving =
            mysqlReceiving ?? throw new ArgumentNullException(nameof(mysqlReceiving));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IReadOnlyDictionary<string, Model_ReceivingPackageAverage>> GetAveragesByPartAsync()
    {
        try
        {
            var result = await _mysqlReceiving.GetPartPackageAveragesAsync();
            if (!result.IsSuccess || result.Data is null)
            {
                _logger.LogWarning(
                    $"Receiving package averages are unavailable: {result.ErrorMessage}"
                );
                return new Dictionary<string, Model_ReceivingPackageAverage>(
                    StringComparer.OrdinalIgnoreCase
                );
            }

            return result
                .Data.Where(static average => !string.IsNullOrWhiteSpace(average.PartID))
                .GroupBy(average => average.PartID.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.OrdinalIgnoreCase
                );
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error loading receiving package averages: {ex.Message}", ex);
            return new Dictionary<string, Model_ReceivingPackageAverage>(
                StringComparer.OrdinalIgnoreCase
            );
        }
    }

    public Model_ReceivingPackageEstimate BuildHistoryEstimate(
        string partID,
        decimal remainingQuantity,
        string? unitOfMeasure,
        IReadOnlyDictionary<string, Model_ReceivingPackageAverage> averages
    )
    {
        var normalizedPartId = partID?.Trim() ?? string.Empty;
        Model_ReceivingPackageAverage? history = null;

        if (normalizedPartId.Length > 0 && averages is not null)
        {
            averages.TryGetValue(normalizedPartId, out history);
        }

        return Helper_ReceivingPackageEstimate.Compute(
            normalizedPartId,
            remainingQuantity,
            unitOfMeasure,
            history
        );
    }

    public IReadOnlyList<Model_ReceivingPackageEstimate> BuildTransactionEstimates(
        IEnumerable<Model_ReceivingLoad> loads,
        IReadOnlyDictionary<string, Model_ReceivingPackageAverage> averages
    )
    {
        var estimates = new List<Model_ReceivingPackageEstimate>();
        if (loads is null)
        {
            return estimates;
        }

        var groups = loads
            .Where(static load =>
                load is not null
                && !load.IsNonPOItem
                && !string.IsNullOrWhiteSpace(load.PartID)
            )
            .GroupBy(static load => load.PartID.Trim(), StringComparer.OrdinalIgnoreCase);

        foreach (var group in groups)
        {
            var partLoads = group.ToList();
            Model_ReceivingPackageAverage? history = null;
            if (averages is not null)
            {
                averages.TryGetValue(group.Key, out history);
            }

            var remaining = partLoads.Max(static load => (decimal)load.RemainingQuantity);
            var transactionLoads = partLoads
                .Where(static load => load.WeightQuantity > 0m)
                .ToList();
            var unitOfMeasure =
                partLoads
                    .Select(static load => load.UnitOfMeasure)
                    .FirstOrDefault(static unit => !string.IsNullOrWhiteSpace(unit))
                ?? "EA";
            var packageTypeName =
                transactionLoads
                    .Select(static load => load.PackageTypeName)
                    .FirstOrDefault(static name => !string.IsNullOrWhiteSpace(name))
                ?? string.Empty;

            var estimate = Helper_ReceivingPackageEstimate.Compute(
                group.Key,
                remaining,
                unitOfMeasure,
                history,
                transactionLoads.Select(static load => load.WeightQuantity),
                subtractTransactionFromRemaining: true,
                transactionPackageTypeName: packageTypeName
            );

            if (estimate.HasAverage)
            {
                estimates.Add(estimate);
            }
        }

        return estimates;
    }
}
