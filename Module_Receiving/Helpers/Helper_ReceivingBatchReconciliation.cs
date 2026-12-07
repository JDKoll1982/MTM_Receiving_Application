using System;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Compares a selection with the total on the paperwork.
/// </summary>
/// <remarks>
/// The comparison is on the absolute variance against a configurable tolerance, so rounding of a few
/// pounds stays quiet while a real difference stays visible. A variance exactly on the tolerance
/// reads as within tolerance: the tolerance is the boundary at which the difference stops being
/// worth a second look.
/// </remarks>
public static class Helper_ReceivingBatchReconciliation
{
    /// <summary>
    /// Computes the reconciliation for a selection total, an optional expected total and the
    /// configured tolerance.
    /// </summary>
    public static Model_ReceivingBatchReconciliation Compute(
        decimal selectedTotal,
        decimal? expectedTotal,
        decimal tolerance
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tolerance);

        if (!expectedTotal.HasValue)
        {
            return new Model_ReceivingBatchReconciliation
            {
                SelectedTotal = selectedTotal,
                ExpectedTotal = null,
                Variance = null,
                BalanceState = Enum_ReceivingBatchBalanceState.Neutral,
                Tolerance = tolerance,
            };
        }

        var variance = selectedTotal - expectedTotal.Value;

        return new Model_ReceivingBatchReconciliation
        {
            SelectedTotal = selectedTotal,
            ExpectedTotal = expectedTotal,
            Variance = variance,
            BalanceState = Classify(variance, tolerance),
            Tolerance = tolerance,
        };
    }

    private static Enum_ReceivingBatchBalanceState Classify(decimal variance, decimal tolerance)
    {
        if (variance == 0m)
        {
            return Enum_ReceivingBatchBalanceState.Balanced;
        }

        if (Math.Abs(variance) <= tolerance)
        {
            return Enum_ReceivingBatchBalanceState.WithinTolerance;
        }

        return variance > 0m
            ? Enum_ReceivingBatchBalanceState.Over
            : Enum_ReceivingBatchBalanceState.Short;
    }
}
