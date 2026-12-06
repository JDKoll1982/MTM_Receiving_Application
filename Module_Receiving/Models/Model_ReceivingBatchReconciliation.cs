namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>How the selection compares with the total on the paperwork.</summary>
public enum Enum_ReceivingBatchBalanceState
{
    /// <summary>No expected total was entered, so nothing was checked.</summary>
    Neutral = 0,

    /// <summary>The two totals are equal.</summary>
    Balanced = 1,

    /// <summary>They differ, but by no more than the configured tolerance.</summary>
    WithinTolerance = 2,

    /// <summary>The selected total is larger than the expected total.</summary>
    Over = 3,

    /// <summary>The selected total is smaller than the expected total.</summary>
    Short = 4,
}

/// <summary>
/// The four facts the operator needs at once: what the selection holds, what the paperwork says, the
/// difference between them, and whether that difference is acceptable.
/// </summary>
public sealed class Model_ReceivingBatchReconciliation
{
    public decimal SelectedTotal { get; init; }

    /// <summary>What the operator typed, held for the session and never rewritten.</summary>
    public decimal? ExpectedTotal { get; init; }

    /// <summary>Selected total minus expected total, signed. Null when no expected total was entered.</summary>
    public decimal? Variance { get; init; }

    public Enum_ReceivingBatchBalanceState BalanceState { get; init; }

    public decimal Tolerance { get; init; }

    /// <summary>Cleared whenever the selection or the expected total changes.</summary>
    public bool IsAcknowledged { get; set; }

    public bool IsNeutral => BalanceState == Enum_ReceivingBatchBalanceState.Neutral;

    /// <summary>True when the batch may not be applied until the operator acknowledges the difference.</summary>
    public bool RequiresAcknowledgement =>
        BalanceState
            is Enum_ReceivingBatchBalanceState.Over
                or Enum_ReceivingBatchBalanceState.Short;

    /// <summary>True when the difference is acknowledged, or when there is nothing to acknowledge.</summary>
    public bool IsSatisfied => !RequiresAcknowledgement || IsAcknowledged;
}
