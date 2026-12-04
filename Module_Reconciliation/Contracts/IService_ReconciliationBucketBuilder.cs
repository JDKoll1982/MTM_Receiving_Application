using System.Collections.Generic;
using MTM_Receiving_Application.Module_Reconciliation.Models;

namespace MTM_Receiving_Application.Module_Reconciliation.Contracts;

/// <summary>
/// Resolves chained transfers into net destination buckets (FR-017, FR-025).
/// </summary>
public interface IService_ReconciliationBucketBuilder
{
    /// <summary>
    /// Computes the net quantity per location from the selected movements. A
    /// location whose net is zero drops out; one that retains quantity stays a
    /// bucket for that remainder.
    /// </summary>
    /// <param name="movements">The selected movement evidence.</param>
    IReadOnlyList<Model_ReconciliationDestinationBucket> Build(
        IReadOnlyList<Model_ReconciliationMovement> movements
    );

    /// <summary>
    /// Computes the net quantity per location from the selected movements, and counts
    /// a receipt that landed straight in its stock location as evidence for that
    /// location. A receipt produces no transfer pair, so without it a location whose
    /// material arrived by direct receipt never becomes a bucket and its rows cannot
    /// be proven (FR-015, LG-15).
    /// </summary>
    /// <param name="movements">The selected movement evidence.</param>
    /// <param name="receipts">The group's receipts, already narrowed to its own purchase order.</param>
    /// <param name="receivingLocation">The location the group's rows were received into.</param>
    IReadOnlyList<Model_ReconciliationDestinationBucket> Build(
        IReadOnlyList<Model_ReconciliationMovement> movements,
        IReadOnlyList<Model_ReconciliationReceipt> receipts,
        string receivingLocation
    );
}
