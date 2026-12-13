using System.Globalization;
using FluentAssertions;
using MTM_Receiving_Application.Module_Reconciliation.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reconciliation.Models;

/// <summary>
/// The residual the group should have left in its receiving location, and the sentence that says why
/// it disagrees with the reconstructed balance.
/// </summary>
public sealed class Model_ReconciliationSourceResidualTests
{
    [Fact]
    public void Difference_ShouldBeNullAndDisagrees_WhenVisualReturnedNoBalance()
    {
        var residual = new Model_ReconciliationSourceResidual
        {
            ReceivingLocation = "V-F0-07",
            ExpectedResidual = 1200m,
            BalanceAsOf = null,
        };

        residual.Difference.Should().BeNull();
        residual.Agrees.Should().BeFalse();

        residual
            .DisagreementReason.Should()
            .Be(
                "The expected residual of 1200 at V-F0-07 could not be checked because Infor Visual returned no balance for that location."
            );
    }

    [Fact]
    public void Agrees_ShouldBeTrue_WhenTheDifferenceIsExactlyZero()
    {
        var agreeing = new Model_ReconciliationSourceResidual
        {
            ReceivingLocation = "V-F0-07",
            ExpectedResidual = 1200m,
            BalanceAsOf = 1200m,
        };
        var closeButNotExact = new Model_ReconciliationSourceResidual
        {
            ReceivingLocation = "V-F0-07",
            ExpectedResidual = 1200m,
            BalanceAsOf = 1199.99m,
        };

        agreeing.Difference.Should().Be(0m);
        agreeing.Agrees.Should().BeTrue();

        closeButNotExact.Agrees.Should().BeFalse("the proof is exact, not tolerant");
    }

    [Fact]
    public void DisagreementReason_ShouldNameExpectedBalanceAndDifference_WhenTheyDiffer()
    {
        var residual = new Model_ReconciliationSourceResidual
        {
            ReceivingLocation = "V-F1-02",
            ExpectedResidual = 1500.5m,
            BalanceAsOf = 1200m,
        };

        residual
            .DisagreementReason.Should()
            .Be(
                "The expected residual of 1500.5 at V-F1-02 does not equal the balance of 1200 as of the receipt day; the difference is 300.5."
            );
    }

    [Fact]
    public void DisagreementReason_ShouldUseTheInvariantCulture_WhenTheMachineCultureUsesCommas()
    {
        var residual = new Model_ReconciliationSourceResidual
        {
            ReceivingLocation = "V-F1-02",
            ExpectedResidual = 1500.5m,
            BalanceAsOf = 1200m,
        };
        var original = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            residual
                .DisagreementReason.Should()
                .Contain("300.5", "the figures are pinned to the invariant culture");
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
