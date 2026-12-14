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

        var reachedLocations = new HashSet<string>(
            group.SourceLocations.Select(Helper_ReconciliationCanonical.Normalize),
            StringComparer.Ordinal
        );

        string receivingLocation = Helper_ReconciliationCanonical.Normalize(
            group.ReceivingLocation
        );

        if (receivingLocation.Length != 0)
        {
            reachedLocations.Add(receivingLocation);
        }

        foreach (Model_ReconciliationReceipt receipt in receipts ?? [])
        {
            string receiptLocation = Helper_ReconciliationCanonical.Normalize(receipt.LocationId);

            if (receiptLocation.Length != 0)
            {
                reachedLocations.Add(receiptLocation);
            }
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
                        reachedLocations,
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
                reachedLocations.Add(
                    Helper_ReconciliationCanonical.Normalize(movement.SourceLocationId)
                );
                reachedLocations.Add(
                    Helper_ReconciliationCanonical.Normalize(movement.DestinationLocationId)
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
        HashSet<string> reachedLocations,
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

        if (reachedLocations.Contains(sourceLocation))
        {
            return true;
        }

        if (
            reachedLocations.Contains(destinationLocation)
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
}
