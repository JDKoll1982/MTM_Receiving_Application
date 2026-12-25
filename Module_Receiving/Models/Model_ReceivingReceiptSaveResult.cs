using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// The outcome of one receipt save, reported per load. Drives the completion screen and the loads offered
/// for printing, so inserted, replayed, conflicted and unmarked loads stay distinguishable.
/// </summary>
public sealed class Model_ReceivingReceiptSaveResult
{
    /// <summary>Loads the queue confirmed as new rows.</summary>
    public IReadOnlyList<Guid> InsertedLoadIds { get; init; } = (Guid[])[];

    /// <summary>Loads already stored with identical values: a verified replay, not a new receipt.</summary>
    public IReadOnlyList<Guid> ReplayedLoadIds { get; init; } = (Guid[])[];

    /// <summary>Loads refused as duplicates whose stored row differs; each identifier names its load.</summary>
    public IReadOnlyList<Guid> ConflictedLoadIds { get; init; } = (Guid[])[];

    /// <summary>Loads saved without a marking because none was resolved.</summary>
    public IReadOnlyList<Guid> UnresolvedMarkingLoadIds { get; init; } = (Guid[])[];

    /// <summary>The safe failure description when the save did not succeed, or null.</summary>
    public Model_ReceivingIncidentResult? Failure { get; init; }

    /// <summary>True when the outcome could not be confirmed, so a retry must reconcile with stored rows first.</summary>
    public bool IsUncertain { get; init; }

    /// <summary>True when the save carries a failure description.</summary>
    public bool HasFailure => Failure is not null;

    /// <summary>True when at least one duplicate was refused because the stored row differs.</summary>
    public bool HasConflicts => ConflictedLoadIds.Count > 0;

    /// <summary>True when at least one load saved without a marking.</summary>
    public bool HasUnresolvedMarkings => UnresolvedMarkingLoadIds.Count > 0;

    /// <summary>True when every submitted row is confirmed in storage with no conflict and nothing left uncertain.</summary>
    public bool IsSuccess => !HasFailure && !IsUncertain && !HasConflicts;

    /// <summary>The confirmed stored rows, inserted and replayed together, which are the only rows offered for printing.</summary>
    public IReadOnlyList<Guid> ConfirmedLoadIds
    {
        get
        {
            if (InsertedLoadIds.Count == 0)
            {
                return ReplayedLoadIds;
            }

            if (ReplayedLoadIds.Count == 0)
            {
                return InsertedLoadIds;
            }

            var confirmed = new List<Guid>(InsertedLoadIds.Count + ReplayedLoadIds.Count);
            confirmed.AddRange(InsertedLoadIds);
            confirmed.AddRange(ReplayedLoadIds);
            return confirmed;
        }
    }
}
