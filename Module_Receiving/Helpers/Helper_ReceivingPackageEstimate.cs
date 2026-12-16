using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Pure calculation and formatting for the receiving load/skid count estimate: the remaining PO
/// quantity divided by the average weight/quantity of one prior load/skid for the part.
/// </summary>
public static class Helper_ReceivingPackageEstimate
{
    /// <summary>
    /// Builds one estimate from an optional history aggregate, optional current-transaction load
    /// quantities, and the quantity still open on the PO line.
    /// </summary>
    public static Model_ReceivingPackageEstimate Compute(
        string partID,
        decimal remainingQuantity,
        string? unitOfMeasure,
        Model_ReceivingPackageAverage? history,
        IEnumerable<decimal>? transactionQuantities = null,
        bool subtractTransactionFromRemaining = false,
        string? transactionPackageTypeName = null
    )
    {
        var historyCount = history is not null && history.LoadCount > 0 ? history.LoadCount : 0;
        var historyTotal = history is { LoadCount: > 0 } ? history.TotalWeightQuantity : 0m;

        var transactionList = new List<decimal>();
        if (transactionQuantities is not null)
        {
            foreach (var quantity in transactionQuantities)
            {
                if (quantity > 0m)
                {
                    transactionList.Add(quantity);
                }
            }
        }

        var transactionCount = transactionList.Count;
        var transactionTotal = transactionList.Sum();
        var sampleCount = historyCount + transactionCount;
        var totalWeight = historyTotal + transactionTotal;

        var remaining = subtractTransactionFromRemaining
            ? Math.Max(0m, remainingQuantity - transactionTotal)
            : remainingQuantity;

        var average = sampleCount > 0 ? totalWeight / sampleCount : 0m;
        var expected =
            average > 0m && remaining > 0m
                ? (int)Math.Ceiling(remaining / average)
                : 0;

        var packageTypeName = !string.IsNullOrWhiteSpace(transactionPackageTypeName)
            ? transactionPackageTypeName.Trim()
            : !string.IsNullOrWhiteSpace(history?.PackageTypeName)
                ? history!.PackageTypeName.Trim()
                : ResolvePackageTypeFromPartID(partID);

        return new Model_ReceivingPackageEstimate
        {
            PartID = partID?.Trim() ?? string.Empty,
            HistoryLoadCount = historyCount,
            TransactionLoadCount = transactionCount,
            TotalWeightQuantity = totalWeight,
            RemainingQuantity = remaining,
            EstimatedPackagesRemaining = expected,
            PackageTypeName = packageTypeName,
            UnitOfMeasure = string.IsNullOrWhiteSpace(unitOfMeasure)
                ? "EA"
                : unitOfMeasure.Trim(),
        };
    }

    /// <summary>
    /// Formats the average for display, such as <c>12,345 LB</c>.
    /// </summary>
    public static string FormatAverage(Model_ReceivingPackageEstimate estimate)
    {
        if (estimate is null || !estimate.HasAverage)
        {
            return string.Empty;
        }

        var unit = string.IsNullOrWhiteSpace(estimate.UnitOfMeasure)
            ? "EA"
            : estimate.UnitOfMeasure.Trim().ToUpperInvariant();

        return $"{estimate.AverageQuantityPerPackage.ToString("#,0", CultureInfo.CurrentCulture)} {unit}";
    }

    /// <summary>
    /// Formats the remaining package count for display, such as <c>~3 Coils</c>.
    /// </summary>
    public static string FormatExpectedCount(Model_ReceivingPackageEstimate estimate)
    {
        if (estimate is null || !estimate.HasAverage)
        {
            return string.Empty;
        }

        var unit = GetPackageUnit(
            estimate.PackageTypeName,
            estimate.PartID,
            estimate.EstimatedPackagesRemaining
        );
        return $"~{estimate.EstimatedPackagesRemaining} {unit}";
    }

    /// <summary>
    /// Returns the package type name for the part, falling back to the part-number prefix convention.
    /// </summary>
    public static string ResolvePackageTypeName(string? packageTypeName, string? partID)
    {
        if (!string.IsNullOrWhiteSpace(packageTypeName))
        {
            return packageTypeName.Trim();
        }

        return ResolvePackageTypeFromPartID(partID);
    }

    private static string ResolvePackageTypeFromPartID(string? partID)
    {
        var upper = partID?.Trim().ToUpperInvariant() ?? string.Empty;

        if (upper.StartsWith("MMC", StringComparison.Ordinal))
        {
            return "Coils";
        }

        if (upper.StartsWith("MMF", StringComparison.Ordinal))
        {
            return "Sheets";
        }

        return "Skids";
    }

    /// <summary>
    /// Returns the singular or plural package unit for the supplied count, such as <c>Coil</c> or
    /// <c>Coils</c>.
    /// </summary>
    public static string GetPackageUnit(string? packageTypeName, string? partID, int count)
    {
        var plural = EnsurePlural(ResolvePackageTypeName(packageTypeName, partID));
        return count == 1 ? Singularize(plural) : plural;
    }

    private static string EnsurePlural(string name)
    {
        if (name.EndsWith('s') || name.EndsWith('S'))
        {
            return name;
        }

        var lower = name.ToLowerInvariant();
        if (
            lower.EndsWith("x", StringComparison.Ordinal)
            || lower.EndsWith("z", StringComparison.Ordinal)
            || lower.EndsWith("ch", StringComparison.Ordinal)
            || lower.EndsWith("sh", StringComparison.Ordinal)
        )
        {
            return name + "es";
        }

        return name + "s";
    }

    private static string Singularize(string name)
    {
        if (name.Length == 0)
        {
            return name;
        }

        var lower = name.ToLowerInvariant();
        if (lower.EndsWith("ies", StringComparison.Ordinal) && name.Length > 3)
        {
            return name[..^3] + "y";
        }

        if (
            lower.EndsWith("ses", StringComparison.Ordinal)
            || lower.EndsWith("xes", StringComparison.Ordinal)
            || lower.EndsWith("zes", StringComparison.Ordinal)
            || lower.EndsWith("ches", StringComparison.Ordinal)
            || lower.EndsWith("shes", StringComparison.Ordinal)
        )
        {
            return name[..^2];
        }

        if (lower.EndsWith('s') && !lower.EndsWith("ss", StringComparison.Ordinal))
        {
            return name[..^1];
        }

        return name;
    }
}
