using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Builds the selection summary from the full load collection.
/// </summary>
/// <remarks>
/// Selection is read from <see cref="Model_ReceivingLoad.IsSelected"/> because the grid only knows
/// the visible page: reading the grid would drop every tick made before a page change, and the
/// operator would see a count that is not the count.
/// </remarks>
public static class Helper_ReceivingBatchSelection
{
    /// <summary>
    /// Summarises the ticked rows in <paramref name="loads"/>.
    /// </summary>
    public static Model_ReceivingBatchSelectionSummary Build(
        IEnumerable<Model_ReceivingLoad> loads
    )
    {
        ArgumentNullException.ThrowIfNull(loads);

        var selected = loads.Where(load => load.IsSelected).ToList();

        if (selected.Count == 0)
        {
            return Model_ReceivingBatchSelectionSummary.Empty;
        }

        var counts = new Dictionary<Enum_ReceivingBatchFieldKey, int>();

        foreach (var key in Enum.GetValues<Enum_ReceivingBatchFieldKey>())
        {
            counts[key] = selected
                .Select(load => Model_ReceivingBatchEditField.ReadValue(load, key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
        }

        return new Model_ReceivingBatchSelectionSummary
        {
            Count = selected.Count,
            CombinedTotal = selected.Sum(load => load.WeightQuantity),
            DistinctParts = selected
                .Select(load => load.PartID?.Trim() ?? string.Empty)
                .Where(part => part.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            DistinctLocations = selected
                .Select(load => load.InitialLocation?.Trim() ?? string.Empty)
                .Where(location => location.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            DistinctValueCounts = counts,
        };
    }
}
