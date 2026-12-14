using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_Reconciliation.Contracts;
using MTM_Receiving_Application.Module_Reconciliation.Models;

namespace MTM_Receiving_Application.Module_Reconciliation.Services;

/// <summary>
/// Resolves chained transfers into net destination buckets. A location is a
/// candidate only when at least one movement arrived in it, so the location the
/// material was received into is never itself a destination bucket. An
/// intermediate location that forwards everything nets to zero and drops out; one
/// that retains quantity stays a bucket for that remainder (FR-017, FR-022, FR-025).
/// </summary>
public sealed class Service_ReconciliationBucketBuilder : IService_ReconciliationBucketBuilder
{
    /// <inheritdoc />
    public IReadOnlyList<Model_ReconciliationDestinationBucket> Build(
        IReadOnlyList<Model_ReconciliationMovement> movements
    ) => Build(movements, (Model_ReconciliationReceipt[])[], string.Empty);

    /// <inheritdoc />
    public IReadOnlyList<Model_ReconciliationDestinationBucket> Build(
        IReadOnlyList<Model_ReconciliationMovement> movements,
        IReadOnlyList<Model_ReconciliationReceipt> receipts,
        string receivingLocation
    )
    {
        ArgumentNullException.ThrowIfNull(movements);
        ArgumentNullException.ThrowIfNull(receipts);

        IReadOnlyList<Model_ReconciliationDestinationBucket> fromMovements = BuildFromMovements(
            movements
        );

        if (receipts.Count == 0)
        {
            return fromMovements;
        }

        return MergeReceiptEvidence(fromMovements, movements, receipts, receivingLocation);
    }

    private static IReadOnlyList<Model_ReconciliationDestinationBucket> BuildFromMovements(
        IReadOnlyList<Model_ReconciliationMovement> movements
    )
    {
        ArgumentNullException.ThrowIfNull(movements);

        var inboundTotals = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var outboundTotals = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var inboundLegs = new Dictionary<string, List<Model_ReconciliationMovement>>(
            StringComparer.Ordinal
        );
        var locationLegs = new Dictionary<string, List<LocationLeg>>(StringComparer.Ordinal);

        foreach (Model_ReconciliationMovement movement in movements)
        {
            string sourceKey = Helper_ReconciliationCanonical.Normalize(movement.SourceLocationId);
            string destinationKey = Helper_ReconciliationCanonical.Normalize(
                movement.DestinationLocationId
            );

            Accumulate(inboundTotals, destinationKey, movement.Quantity);
            Accumulate(outboundTotals, sourceKey, movement.Quantity);

            AppendLeg(
                locationLegs,
                destinationKey,
                movement.TransactionDate,
                movement.DestinationTransactionId,
                movement.Quantity
            );
            AppendLeg(
                locationLegs,
                sourceKey,
                movement.TransactionDate,
                movement.SourceTransactionId,
                -movement.Quantity
            );

            if (inboundLegs.TryGetValue(destinationKey, out var legs) is false)
            {
                legs = [];
                inboundLegs[destinationKey] = legs;
            }

            legs.Add(movement);
        }

        var buckets = new List<Model_ReconciliationDestinationBucket>();

        foreach (string locationKey in inboundLegs.Keys)
        {
            decimal netQuantity = inboundTotals[locationKey] - ReadTotal(outboundTotals, locationKey);

            if (netQuantity <= 0m)
            {
                continue;
            }

            List<Model_ReconciliationMovement> evidence = inboundLegs[locationKey];
            Model_ReconciliationMovement latestInbound = evidence
                .OrderByDescending(movement => movement.TransactionDate)
                .ThenByDescending(movement => movement.DestinationTransactionId)
                .First();

            buckets.Add(
                new Model_ReconciliationDestinationBucket
                {
                    WarehouseId = latestInbound.DestinationWarehouseId.Trim(),
                    LocationId = latestInbound.DestinationLocationId.Trim(),
                    NetQuantity = netQuantity,
                    RemainingQuantity = netQuantity,
                    LatestMovementAt = latestInbound.MovementDateTime,
                    TransactionUserId = latestInbound.TransactionUserId,
                    MovementCount = evidence.Count,
                    EvidenceLocations = BuildEvidence(evidence, latestInbound.DestinationLocationId),
                    RanNegative = RanNegative(locationLegs[locationKey]),
                }
            );
        }

        return buckets
            .OrderByDescending(bucket => bucket.NetQuantity)
            .ThenByDescending(bucket => bucket.LatestMovementAt)
            .ThenBy(bucket => bucket.LocationId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Adds a receipt that landed straight in its stock location to that location's
    /// bucket. The receiving location is skipped - material that stayed there is what
    /// the source residual measures - and a receipt in the same location as a transfer
    /// adds to it rather than replacing it, because both delivered material the group's
    /// rows have to account for. Receipts at another location that later transferred
    /// material out are netted against those outbound transfers before a bucket is made.
    /// </summary>
    private static IReadOnlyList<Model_ReconciliationDestinationBucket> MergeReceiptEvidence(
        IReadOnlyList<Model_ReconciliationDestinationBucket> buckets,
        IReadOnlyList<Model_ReconciliationMovement> movements,
        IReadOnlyList<Model_ReconciliationReceipt> receipts,
        string receivingLocation
    )
    {
        string receivingKey = Helper_ReconciliationCanonical.Normalize(receivingLocation);

        var movementNet = new Dictionary<string, decimal>(StringComparer.Ordinal);

        foreach (Model_ReconciliationMovement movement in movements)
        {
            Accumulate(
                movementNet,
                Helper_ReconciliationCanonical.Normalize(movement.DestinationLocationId),
                movement.Quantity
            );
            Accumulate(
                movementNet,
                Helper_ReconciliationCanonical.Normalize(movement.SourceLocationId),
                -movement.Quantity
            );
        }

        var receiptTotals = new Dictionary<string, decimal>(StringComparer.Ordinal);
        var receiptCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        var latestReceipts = new Dictionary<string, Model_ReconciliationReceipt>(StringComparer.Ordinal);

        foreach (Model_ReconciliationReceipt receipt in receipts)
        {
            string locationKey = Helper_ReconciliationCanonical.Normalize(receipt.LocationId);

            if (locationKey.Length == 0 || receipt.Quantity <= 0m || locationKey == receivingKey)
            {
                continue;
            }

            Accumulate(receiptTotals, locationKey, receipt.Quantity);
            receiptCounts[locationKey] = receiptCounts.GetValueOrDefault(locationKey) + 1;

            if (
                latestReceipts.TryGetValue(locationKey, out Model_ReconciliationReceipt? latest) is false
                || receipt.ReceiptDateTime > latest.ReceiptDateTime
            )
            {
                latestReceipts[locationKey] = receipt;
            }
        }

        var merged = buckets.ToList();

        foreach (KeyValuePair<string, decimal> receiptTotal in receiptTotals)
        {
            string locationKey = receiptTotal.Key;
            decimal netQuantity = ReadTotal(movementNet, locationKey) + receiptTotal.Value;

            if (netQuantity <= 0m)
            {
                continue;
            }

            Model_ReconciliationReceipt latestReceipt = latestReceipts[locationKey];
            int existingIndex = merged.FindIndex(bucket =>
                Helper_ReconciliationCanonical.LocationsEqual(bucket.LocationId, locationKey)
            );

            if (existingIndex < 0)
            {
                merged.Add(
                    new Model_ReconciliationDestinationBucket
                    {
                        WarehouseId = latestReceipt.WarehouseId.Trim(),
                        LocationId = latestReceipt.LocationId.Trim(),
                        NetQuantity = netQuantity,
                        RemainingQuantity = netQuantity,
                        LatestMovementAt = latestReceipt.ReceiptDateTime,
                        TransactionUserId = latestReceipt.ReceiptUserId,
                        MovementCount = receiptCounts[locationKey],
                        EvidenceLocations = $"receipt → {latestReceipt.LocationId.Trim()}",
                        RanNegative = false,
                    }
                );

                continue;
            }

            Model_ReconciliationDestinationBucket existing = merged[existingIndex];

            merged[existingIndex] = new Model_ReconciliationDestinationBucket
            {
                WarehouseId = existing.WarehouseId,
                LocationId = existing.LocationId,
                NetQuantity = netQuantity,
                RemainingQuantity = netQuantity,
                AllocatedQuantity = existing.AllocatedQuantity,
                LatestMovementAt =
                    latestReceipt.ReceiptDateTime > existing.LatestMovementAt
                        ? latestReceipt.ReceiptDateTime
                        : existing.LatestMovementAt,
                TransactionUserId = existing.TransactionUserId,
                MovementCount = existing.MovementCount + receiptCounts[locationKey],
                EvidenceLocations = existing.EvidenceLocations,
                RanNegative = existing.RanNegative,
            };
        }

        return merged
            .OrderByDescending(bucket => bucket.NetQuantity)
            .ThenByDescending(bucket => bucket.LatestMovementAt)
            .ThenBy(bucket => bucket.LocationId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void Accumulate(Dictionary<string, decimal> totals, string key, decimal quantity)
    {
        if (totals.TryGetValue(key, out decimal existing) is false)
        {
            totals[key] = quantity;
            return;
        }

        totals[key] = existing + quantity;
    }

    private static decimal ReadTotal(Dictionary<string, decimal> totals, string key) =>
        totals.TryGetValue(key, out decimal total) ? total : 0m;

    private static void AppendLeg(
        Dictionary<string, List<LocationLeg>> locationLegs,
        string key,
        DateTime at,
        int transactionId,
        decimal delta
    )
    {
        if (locationLegs.TryGetValue(key, out var legs) is false)
        {
            legs = [];
            locationLegs[key] = legs;
        }

        legs.Add(new LocationLeg(at, transactionId, delta));
    }

    private static bool RanNegative(List<LocationLeg> legs)
    {
        decimal running = 0m;

        foreach (LocationLeg leg in legs.OrderBy(leg => leg.At).ThenBy(leg => leg.TransactionId))
        {
            running += leg.Delta;

            if (running < 0m)
            {
                return true;
            }
        }

        return false;
    }

    private static string BuildEvidence(
        IReadOnlyCollection<Model_ReconciliationMovement> inbound,
        string destinationLocation
    )
    {
        IEnumerable<string> sources = inbound
            .Select(movement => movement.SourceLocationId.Trim())
            .Where(source => source.Length != 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(source => source, StringComparer.OrdinalIgnoreCase);

        return string.Join(" → ", sources.Append(destinationLocation.Trim()));
    }

    private readonly record struct LocationLeg(DateTime At, int TransactionId, decimal Delta);
}
