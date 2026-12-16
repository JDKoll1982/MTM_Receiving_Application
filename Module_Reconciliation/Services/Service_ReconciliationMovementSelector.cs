using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_Reconciliation.Contracts;
using MTM_Receiving_Application.Module_Reconciliation.Models;

namespace MTM_Receiving_Application.Module_Reconciliation.Services;

/// <summary>
/// Narrows a part's movements down to the ones reachable from one group's own
/// evidence. A movement is reachable when its source has already been reached or its
/// purchase order key is one of the group's seeds, and the pass repeats until nothing
/// more is admitted so a chained transfer is followed to its end (FR-017, FR-030).
/// </summary>
/// <remarks>
/// The walk is bidirectional on purpose. A row's saved location is frequently the
/// destination the material already reached, so matching on the source alone would
/// reject the very movement that delivered it and report the part as not found.
/// Transfer rows in Infor Visual usually carry no purchase order, so the purchase
/// order branch cannot rescue those groups.
/// <para>
/// Backwards admission is limited to an <em>unambiguous</em> delivery: a destination
/// reached only because a row is saved there is walked back only when exactly one
/// movement arrived in it. A busy location can collect unrelated transfers from other
/// sources (another skid moved from a neighbouring location into the same lane), and
/// admitting those would credit the group's rows with quantity that never came from
/// this receipt - which is what reported a false Extra Surplus.
/// </para>
/// <para>
/// Only movements booked at or after the group's own receipt time count. Another
/// user moving the same part into the same location earlier in the day is not
/// transport of this material, and counting it would report the destination as
/// having received more than these rows account for.
/// </para>
/// </remarks>
public sealed class Service_ReconciliationMovementSelector
    : IService_ReconciliationMovementSelector
{
    /// <inheritdoc />
    public IReadOnlyList<Model_ReconciliationMovement> Select(
        Model_ReconciliationGroup group,
        IReadOnlyList<Model_ReconciliationMovement> movements,
        IReadOnlyList<Model_ReconciliationReceipt>? receipts = null
    )
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(movements);

        var savedLocations = new HashSet<string>(
            group.SourceLocations.Select(Helper_ReconciliationCanonical.Normalize),
            StringComparer.Ordinal
        );

        var reachedAt = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        var receiptLocations = new HashSet<string>(StringComparer.Ordinal);

        foreach (Model_ReconciliationReceipt receipt in receipts ?? [])
        {
            string receiptLocation = Helper_ReconciliationCanonical.Normalize(receipt.LocationId);

            if (receiptLocation.Length == 0)
            {
                continue;
            }

            receiptLocations.Add(receiptLocation);
            RecordReached(reachedAt, receiptLocation, receipt.ReceiptDateTime);
        }

        string receivingLocation = Helper_ReconciliationCanonical.Normalize(
            group.ReceivingLocation
        );

        // With receipt evidence the receipt locations seed the walk. A saved location that
        // no receipt landed in is only a backward destination, so an outbound from it before
        // the group's material actually arrived there is not mistaken for transport.
        if (
            receivingLocation.Length != 0
            && (receiptLocations.Count == 0 || receiptLocations.Contains(receivingLocation))
        )
        {
            RecordReached(reachedAt, receivingLocation, EarliestReceiptTime(group) ?? DateTime.MinValue);
        }

        var allowedPurchaseOrderKeys = new HashSet<string>(
            group.Rows
                .Select(row =>
                    Helper_ReconciliationCanonical.PurchaseOrderKey(
                        row.PurchaseOrderNumber,
                        row.PurchaseOrderLineNumber
                    )
                )
                .Where(key => key.Length != 0),
            StringComparer.Ordinal
        );

        DateTime? receivedNotBefore = EarliestReceiptTime(group);

        var pending = movements
            .Where(movement => movement.IsSameLocation is false)
            .Where(movement => WasBookedAfterReceipt(movement, receivedNotBefore))
            .ToList();

        Dictionary<string, int> inboundCounts = pending
            .GroupBy(
                movement =>
                    Helper_ReconciliationCanonical.Normalize(movement.DestinationLocationId),
                StringComparer.Ordinal
            )
            .ToDictionary(grouping => grouping.Key, grouping => grouping.Count(), StringComparer.Ordinal);

        var selected = new List<Model_ReconciliationMovement>();

        bool admittedAny = true;

        while (admittedAny && pending.Count > 0)
        {
            admittedAny = false;

            for (int index = pending.Count - 1; index >= 0; index--)
            {
                Model_ReconciliationMovement movement = pending[index];

                if (
                    IsReachable(
                        movement,
                        reachedAt,
                        savedLocations,
                        allowedPurchaseOrderKeys,
                        inboundCounts
                    )
                    is false
                )
                {
                    continue;
                }

                selected.Add(movement);
                pending.RemoveAt(index);
                RecordReached(
                    reachedAt,
                    Helper_ReconciliationCanonical.Normalize(movement.SourceLocationId),
                    movement.MovementDateTime
                );
                RecordReached(
                    reachedAt,
                    Helper_ReconciliationCanonical.Normalize(movement.DestinationLocationId),
                    movement.MovementDateTime
                );
                admittedAny = true;
            }
        }

        return selected
            .OrderBy(movement => movement.TransactionDate)
            .ThenBy(movement => movement.DestinationTransactionId)
            .ThenBy(movement => movement.SourceTransactionId)
            .ToList();
    }

    /// <summary>
    /// The moment the group's material arrived, which is the earliest receipt stamp
    /// its rows carry. A group with no stamp keeps every movement in the window.
    /// </summary>
    private static DateTime? EarliestReceiptTime(Model_ReconciliationGroup group)
    {
        DateTime? earliest = null;

        foreach (Model_ReconciliationRow row in group.Rows)
        {
            if (row.ReceivedAt is not DateTime received)
            {
                continue;
            }

            if (earliest is null || received < earliest.Value)
            {
                earliest = received;
            }
        }

        return earliest;
    }

    /// <summary>
    /// A movement booked before the material was received cannot have carried it.
    /// A stamp with no time of day is a date-only record - Visual had no create date
    /// and the date column holds no clock - so it is never excluded on time alone.
    /// </summary>
    private static bool WasBookedAfterReceipt(
        Model_ReconciliationMovement movement,
        DateTime? receivedNotBefore
    )
    {
        if (receivedNotBefore is not DateTime notBefore)
        {
            return true;
        }

        DateTime booked = movement.MovementDateTime;

        if (booked.TimeOfDay == TimeSpan.Zero)
        {
            return true;
        }

        return booked >= notBefore;
    }

    private static bool IsReachable(
        Model_ReconciliationMovement movement,
        IReadOnlyDictionary<string, DateTime> reachedAt,
        IReadOnlySet<string> savedLocations,
        HashSet<string> allowedPurchaseOrderKeys,
        IReadOnlyDictionary<string, int> inboundCounts
    )
    {
        string sourceLocation = Helper_ReconciliationCanonical.Normalize(
            movement.SourceLocationId
        );
        string destinationLocation = Helper_ReconciliationCanonical.Normalize(
            movement.DestinationLocationId
        );

        if (
            reachedAt.TryGetValue(sourceLocation, out DateTime sourceReachedAt)
            && WasBookedAfterLocationReached(movement, sourceReachedAt)
        )
        {
            return true;
        }

        if (
            (reachedAt.ContainsKey(destinationLocation) || savedLocations.Contains(destinationLocation))
            && inboundCounts.TryGetValue(destinationLocation, out int inboundCount)
            && inboundCount == 1
        )
        {
            return true;
        }

        string purchaseOrderKey = Helper_ReconciliationCanonical.PurchaseOrderKey(
            movement.PurchaseOrderNumber,
            movement.PurchaseOrderLineNumber
        );

        return purchaseOrderKey.Length != 0 && allowedPurchaseOrderKeys.Contains(purchaseOrderKey);
    }

    private static bool WasBookedAfterLocationReached(
        Model_ReconciliationMovement movement,
        DateTime locationReachedAt
    )
    {
        DateTime booked = movement.MovementDateTime;

        if (
            booked.TimeOfDay == TimeSpan.Zero
            || locationReachedAt == DateTime.MinValue
            || locationReachedAt.TimeOfDay == TimeSpan.Zero
        )
        {
            // Date-only stamps carry no clock, so they cannot prove an ordering either way.
            return true;
        }

        return booked >= locationReachedAt;
    }

    private static void RecordReached(
        Dictionary<string, DateTime> reachedAt,
        string locationKey,
        DateTime reachedDateTime
    )
    {
        if (locationKey.Length == 0)
        {
            return;
        }

        DateTime normalized =
            reachedDateTime.TimeOfDay == TimeSpan.Zero ? DateTime.MinValue : reachedDateTime;

        if (
            reachedAt.TryGetValue(locationKey, out DateTime existing) is false
            || normalized < existing
        )
        {
            reachedAt[locationKey] = normalized;
        }
    }
}
