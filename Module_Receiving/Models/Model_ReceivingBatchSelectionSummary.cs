using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// What a selection holds, read from the full load collection rather than from the visible page, so
/// a tick made three pages ago still counts.
/// </summary>
public sealed class Model_ReceivingBatchSelectionSummary
{
    public int Count { get; init; }

    /// <summary>The combined weight or quantity. A zero-weight skid counts and contributes zero.</summary>
    public decimal CombinedTotal { get; init; }

    public IReadOnlyList<string> DistinctParts { get; init; } = (string[])[];

    public IReadOnlyList<string> DistinctLocations { get; init; } = (string[])[];

    /// <summary>How many distinct values the selection holds for each field, blank included.</summary>
    public IReadOnlyDictionary<Enum_ReceivingBatchFieldKey, int> DistinctValueCounts { get; init; } =
        new Dictionary<Enum_ReceivingBatchFieldKey, int>();

    public bool IsEmpty => Count == 0;

    public static Model_ReceivingBatchSelectionSummary Empty { get; } = new();
}
