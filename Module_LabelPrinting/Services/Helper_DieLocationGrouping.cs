using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Groups part/die entries that share the same die location onto 6 x 4 labels of at most four dies,
/// splitting a location that holds more than four entries onto additional labels.
/// </summary>
public static class Helper_DieLocationGrouping
{
    /// <summary>The most dies one 6 x 4 label can show.</summary>
    public const int MaximumDiesPerLabel = 4;

    /// <summary>
    /// Builds the labels for the supplied entries, preserving the order the entries were added and the
    /// order each location first appeared. Entries with a missing part, die or location are ignored.
    /// </summary>
    /// <param name="entries">The validated part/die/location entries in print order.</param>
    /// <returns>The labels to print, each carrying one to four dies.</returns>
    public static IReadOnlyList<Model_DieLocationLabel> BuildLabels(
        IReadOnlyList<Model_DieLocationPartEntry> entries
    )
    {
        if (entries is null || entries.Count == 0)
        {
            return (Model_DieLocationLabel[])[];
        }

        var locationOrder = new List<string>();
        var chunks = new Dictionary<string, List<List<Model_DieLocationEntry>>>(
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var entry in entries)
        {
            if (
                entry is null
                || string.IsNullOrWhiteSpace(entry.PartNumber)
                || string.IsNullOrWhiteSpace(entry.DieNumber)
                || string.IsNullOrWhiteSpace(entry.Location)
            )
            {
                continue;
            }

            var location = entry.Location.Trim();

            if (!chunks.TryGetValue(location, out var locationChunks))
            {
                locationChunks = new List<List<Model_DieLocationEntry>>();
                chunks[location] = locationChunks;
                locationOrder.Add(location);
            }

            if (
                locationChunks.Count == 0
                || locationChunks[^1].Count >= MaximumDiesPerLabel
            )
            {
                // Every further group of four for the same location becomes the next label
                // (label 2, label 3 and so on), so a location is never dropped or truncated.
                locationChunks.Add(new List<Model_DieLocationEntry>());
            }

            locationChunks[^1]
                .Add(new Model_DieLocationEntry(entry.PartNumber.Trim(), entry.DieNumber.Trim()));
        }

        var labels = new List<Model_DieLocationLabel>();

        foreach (var location in locationOrder)
        {
            foreach (var chunk in chunks[location])
            {
                labels.Add(new Model_DieLocationLabel(location, chunk));
            }
        }

        IReadOnlyList<Model_DieLocationLabel> result = labels;
        return result;
    }
}
