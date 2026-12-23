using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Decides which edit rows have pending work: the persisted identity each row is tracked under, the
/// snapshot diff against the loaded values, and the pending edit set of changed rows plus staged deletions.
/// </summary>
/// <remarks>
/// A row with no history record number, no queue row number and no application identifier is refused
/// rather than sharing an empty key, because two imported rows keyed on an empty identity would let one
/// overwrite the other.
/// </remarks>
public static class Helper_Receiving_EditDiff
{
    /// <summary>The row fields the diff compares, in the order the snapshot holds them.</summary>
    public static IReadOnlyList<string> ComparedFields { get; } =
        (string[])
            [
                nameof(Model_ReceivingLoad.PartID),
                nameof(Model_ReceivingLoad.PartType),
                nameof(Model_ReceivingLoad.PoNumber),
                nameof(Model_ReceivingLoad.PoLineNumber),
                nameof(Model_ReceivingLoad.LoadNumber),
                nameof(Model_ReceivingLoad.WeightQuantity),
                nameof(Model_ReceivingLoad.HeatLotNumber),
                nameof(Model_ReceivingLoad.InitialLocation),
                nameof(Model_ReceivingLoad.PackagesPerLoad),
                nameof(Model_ReceivingLoad.PackageTypeName),
                nameof(Model_ReceivingLoad.WeightPerPackage),
                nameof(Model_ReceivingLoad.IsNonPOItem),
                nameof(Model_ReceivingLoad.ReceivedDate),
            ];

    /// <summary>
    /// The row's persisted identity (<c>history:{id}</c>, <c>queue:{id}</c> or <c>load:{guid}</c>), or null
    /// when the row carries none.
    /// </summary>
    public static string? TryGetPersistedKey(Model_ReceivingLoad? load) =>
        Model_ReceivingEditSnapshot.TryCreateKey(load);

    /// <summary>
    /// The row's persisted identity, failing rather than returning an empty key when the row has none.
    /// </summary>
    public static string GetPersistedKey(Model_ReceivingLoad load) =>
        Model_ReceivingEditSnapshot.CreateKey(load);

    /// <summary>
    /// The names of the fields whose current value differs from the loaded snapshot. Empty when the row
    /// still matches what was loaded.
    /// </summary>
    public static IReadOnlyList<string> GetChangedFields(
        Model_ReceivingEditSnapshot snapshot,
        Model_ReceivingLoad load
    )
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(load);

        var changed = new List<string>();

        if (!string.Equals(snapshot.PartID, load.PartID, StringComparison.Ordinal))
        {
            changed.Add(nameof(Model_ReceivingLoad.PartID));
        }

        if (!string.Equals(snapshot.PartType, load.PartType, StringComparison.Ordinal))
        {
            changed.Add(nameof(Model_ReceivingLoad.PartType));
        }

        if (!string.Equals(snapshot.PoNumber, load.PoNumber, StringComparison.Ordinal))
        {
            changed.Add(nameof(Model_ReceivingLoad.PoNumber));
        }

        if (!string.Equals(snapshot.PoLineNumber, load.PoLineNumber, StringComparison.Ordinal))
        {
            changed.Add(nameof(Model_ReceivingLoad.PoLineNumber));
        }

        if (snapshot.LoadNumber != load.LoadNumber)
        {
            changed.Add(nameof(Model_ReceivingLoad.LoadNumber));
        }

        if (snapshot.WeightQuantity != load.WeightQuantity)
        {
            changed.Add(nameof(Model_ReceivingLoad.WeightQuantity));
        }

        if (!string.Equals(snapshot.InitialLocation, load.InitialLocation, StringComparison.Ordinal))
        {
            changed.Add(nameof(Model_ReceivingLoad.InitialLocation));
        }

        if (!string.Equals(snapshot.Heat, load.HeatLotNumber, StringComparison.Ordinal))
        {
            changed.Add(nameof(Model_ReceivingLoad.HeatLotNumber));
        }

        if (snapshot.PackagesPerLoad != load.PackagesPerLoad)
        {
            changed.Add(nameof(Model_ReceivingLoad.PackagesPerLoad));
        }

        if (!string.Equals(snapshot.PackageTypeName, load.PackageTypeName, StringComparison.Ordinal))
        {
            changed.Add(nameof(Model_ReceivingLoad.PackageTypeName));
        }

        if (snapshot.WeightPerPackage != load.WeightPerPackage)
        {
            changed.Add(nameof(Model_ReceivingLoad.WeightPerPackage));
        }

        if (snapshot.IsNonPoItem != load.IsNonPOItem)
        {
            changed.Add(nameof(Model_ReceivingLoad.IsNonPOItem));
        }

        if (snapshot.ReceivedDate != load.ReceivedDate)
        {
            changed.Add(nameof(Model_ReceivingLoad.ReceivedDate));
        }

        return changed;
    }

    /// <summary>True when at least one compared field differs from the snapshot.</summary>
    public static bool HasChanges(Model_ReceivingEditSnapshot snapshot, Model_ReceivingLoad load) =>
        GetChangedFields(snapshot, load).Count > 0;

    /// <summary>
    /// Builds the pending edit set: the rows whose fields differ from their snapshot (or that have no
    /// snapshot yet) plus the rows staged for deletion. A row whose persisted identity cannot be resolved
    /// fails the set instead of joining it under an empty key.
    /// </summary>
    /// <param name="rows">The loaded rows currently in the editor.</param>
    /// <param name="snapshots">The loaded values, keyed by persisted identity.</param>
    /// <param name="deletedRows">Rows the operator staged for deletion.</param>
    public static PendingEditSet BuildPendingEditSet(
        IEnumerable<Model_ReceivingLoad>? rows,
        IReadOnlyDictionary<string, Model_ReceivingEditSnapshot>? snapshots,
        IEnumerable<Model_ReceivingLoad>? deletedRows = null
    )
    {
        var changedRows = new List<Model_ReceivingLoad>();
        var changedFieldsByKey = new Dictionary<string, IReadOnlyList<string>>(
            StringComparer.Ordinal
        );

        if (rows is not null)
        {
            foreach (var row in rows)
            {
                if (row is null)
                {
                    continue;
                }

                var key = TryGetPersistedKey(row);

                if (key is null)
                {
                    return PendingEditSet.Failed(MissingIdentityReason);
                }

                if (snapshots is null || !snapshots.TryGetValue(key, out var snapshot) || snapshot is null)
                {
                    changedRows.Add(row);
                    changedFieldsByKey[key] = ComparedFields;
                    continue;
                }

                var changedFields = GetChangedFields(snapshot, row);

                if (changedFields.Count > 0)
                {
                    changedRows.Add(row);
                    changedFieldsByKey[key] = changedFields;
                }
            }
        }

        var deleted = new List<Model_ReceivingLoad>();

        if (deletedRows is not null)
        {
            foreach (var row in deletedRows)
            {
                if (row is null)
                {
                    continue;
                }

                if (TryGetPersistedKey(row) is null)
                {
                    return PendingEditSet.Failed(MissingIdentityReason);
                }

                deleted.Add(row);
            }
        }

        return new PendingEditSet
        {
            ChangedRows = changedRows,
            DeletedRows = deleted,
            ChangedFieldsByKey = changedFieldsByKey,
        };
    }

    private static string MissingIdentityReason =>
        "A row in the edit grid has no saved record number, queue number or load identifier.";

    /// <summary>
    /// The rows with pending work: the changed rows, the staged deletions, the fields that differ for each
    /// changed row, and the failure when a row had no identity to track under.
    /// </summary>
    public sealed class PendingEditSet
    {
        /// <summary>The rows whose fields differ from their snapshot, or that have no snapshot yet.</summary>
        public IReadOnlyList<Model_ReceivingLoad> ChangedRows { get; init; } = (Model_ReceivingLoad[])[];

        /// <summary>The rows the operator staged for deletion.</summary>
        public IReadOnlyList<Model_ReceivingLoad> DeletedRows { get; init; } = (Model_ReceivingLoad[])[];

        /// <summary>The differing field names for each changed row, keyed by persisted identity.</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<string>> ChangedFieldsByKey { get; init; } =
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);

        /// <summary>The reason the set could not be built, or null when every row had an identity.</summary>
        public string? FailureReason { get; init; }

        /// <summary>True when a row had no persisted identity, so nothing may be written.</summary>
        public bool HasFailure => FailureReason is not null;

        /// <summary>True when there is a changed row or a staged deletion to save or to prompt about.</summary>
        public bool HasPendingWork => ChangedRows.Count > 0 || DeletedRows.Count > 0;

        internal static PendingEditSet Failed(string reason) => new() { FailureReason = reason };
    }
}
