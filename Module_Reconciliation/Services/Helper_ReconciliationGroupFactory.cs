using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_Reconciliation.Models;

namespace MTM_Receiving_Application.Module_Reconciliation.Services;

/// <summary>
/// Builds a group from its key and rows so purchase-order and non-purchase-order
/// grouping share one definition of the source locations and residual anchor.
/// </summary>
public static class Helper_ReconciliationGroupFactory
{
    /// <summary>
    /// Creates the group with its rows ordered by load number and load id, and with
    /// the saved locations reduced to their canonical source set.
    /// </summary>
    /// <param name="key">The group's identity.</param>
    /// <param name="rows">The rows assigned to the group.</param>
    public static Model_ReconciliationGroup Create(
        Model_ReconciliationGroupKey key,
        IReadOnlyList<Model_ReconciliationRow> rows
    )
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(rows);

        string[] savedLocations = rows
            .Select(row => row.SavedLocation.Trim())
            .Where(location => location.Length != 0)
            .ToArray();

        var sourceLocations = new HashSet<string>(
            savedLocations.Select(Helper_ReconciliationCanonical.Normalize),
            StringComparer.Ordinal
        );
        sourceLocations.Remove(string.Empty);

        return new Model_ReconciliationGroup
        {
            Key = key,
            Rows = rows.OrderBy(row => row.LoadNumber ?? int.MaxValue)
                .ThenBy(row => row.LoadId ?? Guid.Empty)
                .ToList(),
            SourceLocations = sourceLocations,
            ReceivingLocation = Helper_ReconciliationCanonical.MostCommonLocation(savedLocations),
        };
    }
}
