using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

/// <summary>
/// Covers the reconciliation arithmetic. The worked example from the feature request is 136,500
/// selected against 154,540 expected, a shortfall of 18,040.
/// </summary>
public sealed class Helper_ReceivingBatchReconciliationTests
{
    [Fact]
    public void Compute_ShouldReadNeutral_WhenNoExpectedTotalWasEntered()
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(136500m, null, 25m);

        reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.Neutral);
        reconciliation.Variance.Should().BeNull();
        reconciliation.RequiresAcknowledgement.Should().BeFalse();
    }

    [Fact]
    public void Compute_ShouldReadBalanced_WhenTheTwoTotalsAreEqual()
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(136500m, 136500m, 25m);

        reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.Balanced);
        reconciliation.Variance.Should().Be(0m);
        reconciliation.RequiresAcknowledgement.Should().BeFalse();
    }

    [Fact]
    public void Compute_ShouldReportASignedShortfall_ForTheWorkedExample()
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(136500m, 154540m, 25m);

        reconciliation.Variance.Should().Be(-18040m);
        reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.Short);
        reconciliation.RequiresAcknowledgement.Should().BeTrue();
    }

    [Fact]
    public void Compute_ShouldReadOver_WhenTheSelectionExceedsTheExpectedTotal()
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(160000m, 154540m, 25m);

        reconciliation.Variance.Should().Be(5460m);
        reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.Over);
    }

    [Fact]
    public void Compute_ShouldReadWithinTolerance_WhenTheVarianceIsInsideIt()
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(136520m, 136500m, 25m);

        reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.WithinTolerance);
        reconciliation.RequiresAcknowledgement.Should().BeFalse();
    }

    [Theory]
    [InlineData(136525)]
    [InlineData(136475)]
    public void Compute_ShouldReadWithinTolerance_WhenTheVarianceIsExactlyOnTheTolerance(
        decimal selectedTotal)
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(
            selectedTotal,
            136500m,
            25m
        );

        reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.WithinTolerance);
        reconciliation.IsSatisfied.Should().BeTrue();
    }

    [Fact]
    public void Compute_ShouldDemandOneAcknowledgement_WhenTheVarianceIsOutsideTheTolerance()
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(136600m, 136500m, 25m);

        reconciliation.RequiresAcknowledgement.Should().BeTrue();
        reconciliation.IsSatisfied.Should().BeFalse();
    }

    [Fact]
    public void Compute_ShouldBeSatisfied_OnlyAfterOneAcknowledgement()
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(136600m, 136500m, 25m);

        reconciliation.IsAcknowledged = true;

        reconciliation.IsSatisfied.Should().BeTrue();
    }

    [Fact]
    public void Compute_ShouldNeverRewriteTheExpectedTotal_WhenTheBatchDoesNotBalance()
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(136500m, 154540m, 25m);

        reconciliation.ExpectedTotal.Should().Be(154540m);
    }
}
