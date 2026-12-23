namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// The exact counts one Edit Mode save confirmed: the changed rows that were updated and the staged
/// deletions that were removed. Both counts are zero when the batch failed and nothing committed.
/// </summary>
public sealed class Model_ReceivingEditBatchResult
{
    /// <summary>The changed rows the transaction confirmed as updated.</summary>
    public int ConfirmedUpdateCount { get; init; }

    /// <summary>The staged deletions the transaction confirmed as removed.</summary>
    public int ConfirmedDeleteCount { get; init; }

    /// <summary>Nothing was confirmed, as when the batch failed.</summary>
    public static Model_ReceivingEditBatchResult None { get; } = new();
}
