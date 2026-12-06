using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers reconciliation through the Edit Mode view model's public surface: the four facts the
/// operator sees, the tolerance boundary, and the acknowledgement that an out-of-tolerance batch
/// demands.
/// </summary>
public sealed class ViewModel_Receiving_EditModeReconciliationTests
{
    [Fact]
    public async Task ExpectedTotalText_ShouldSurfaceTotalsAndVariance_WhenTheOperatorTypes()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);
        viewModel.ExpectedTotalText = "154540";

        viewModel.Reconciliation.SelectedTotal.Should().Be(136500m);
        viewModel.Reconciliation.ExpectedTotal.Should().Be(154540m);
        viewModel.Reconciliation.Variance.Should().Be(-18040m);
        viewModel.Reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.Short);
    }

    [Fact]
    public async Task ExpectedTotalText_ShouldReadBalanced_WhenTheTwoTotalsAreEqual()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);

        viewModel.ExpectedTotalText = "136500";

        viewModel.Reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.Balanced);
        viewModel.IsAcknowledgementRequired.Should().BeFalse();
    }

    [Theory]
    [InlineData("136520")]
    [InlineData("136525")]
    public async Task ExpectedTotalText_ShouldReadWithinToleranceAndBlockNothing_WhenInsideOrOnTheTolerance(
        string expectedTotal)
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);

        viewModel.ExpectedTotalText = expectedTotal;

        viewModel.Reconciliation.BalanceState.Should().Be(
            Enum_ReceivingBatchBalanceState.WithinTolerance
        );
        viewModel.IsAcknowledgementRequired.Should().BeFalse();
    }

    [Fact]
    public async Task AcknowledgeReconciliation_ShouldClearTheRequirement_WhenTheBatchDoesNotBalance()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);
        viewModel.ExpectedTotalText = "154540";
        viewModel.IsAcknowledgementRequired.Should().BeTrue();

        viewModel.AcknowledgeReconciliationCommand.Execute(null);

        viewModel.IsAcknowledgementRequired.Should().BeFalse();
    }

    [Fact]
    public async Task AcknowledgeReconciliation_ShouldBeDiscarded_WhenTheSelectionChanges()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);
        viewModel.ExpectedTotalText = "154540";
        viewModel.AcknowledgeReconciliationCommand.Execute(null);

        viewModel.Loads[0].IsSelected = false;

        viewModel.IsAcknowledgementRequired.Should().BeTrue();
    }

    [Fact]
    public async Task AcknowledgeReconciliation_ShouldBeDiscarded_WhenTheExpectedTotalChanges()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);
        viewModel.ExpectedTotalText = "154540";
        viewModel.AcknowledgeReconciliationCommand.Execute(null);

        viewModel.ExpectedTotalText = "154541";

        viewModel.IsAcknowledgementRequired.Should().BeTrue();
    }

    [Fact]
    public async Task ExpectedTotalText_ShouldNeverBeRewritten_WhenTheSelectionChanges()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);
        viewModel.ExpectedTotalText = "154540";

        viewModel.Loads[0].IsSelected = false;

        viewModel.ExpectedTotalText.Should().Be("154540");
        viewModel.Reconciliation.ExpectedTotal.Should().Be(154540m);
    }

    [Fact]
    public async Task ExpectedTotalText_ShouldReadNeutral_WhenNothingWasEntered()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);

        viewModel.Reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.Neutral);
        viewModel.IsAcknowledgementRequired.Should().BeFalse();
        viewModel.HasExpectedTotal.Should().BeFalse();
    }

    [Fact]
    public async Task ExpectedTotalText_ShouldRecomputeTheSelectedTotal_WhenTheSelectionChanges()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);

        viewModel.Loads[0].IsSelected = false;

        viewModel.Reconciliation.SelectedTotal.Should().Be(91000m);
    }

    [Fact]
    public async Task SaveAsync_ShouldRefuseToReachStorage_WhenTheBatchIsOutsideToleranceAndUnacknowledged()
    {
        var workflow = new Mock<IService_ReceivingWorkflow>();
        var viewModel = await CreateViewModelAsync(ticked: 3, workflow: workflow);
        viewModel.ExpectedTotalText = "154540";
        viewModel.IsAcknowledgementRequired.Should().BeTrue();

        await viewModel.SaveCommand.ExecuteAsync(null);

        workflow.Verify(service => service.AdvanceToNextStepAsync(), Times.Never);
    }

    [Fact]
    public async Task SaveAsync_ShouldSave_WhenTheOperatorAcknowledgedTheOutOfToleranceBatch()
    {
        var workflow = new Mock<IService_ReceivingWorkflow>();
        var viewModel = await CreateViewModelAsync(ticked: 3, workflow: workflow);
        viewModel.ExpectedTotalText = "154540";
        viewModel.AcknowledgeReconciliationCommand.Execute(null);
        viewModel.IsAcknowledgementRequired.Should().BeFalse();

        await viewModel.SaveCommand.ExecuteAsync(null);

        workflow.Verify(service => service.AdvanceToNextStepAsync(), Times.Once);
    }

    [Fact]
    public async Task SelectAllMatching_ShouldRecomputeTheReconciliation_WhenRowsBeyondTheFirstPageAreTicked()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );
        viewModel.ExpectedTotalText = "1820000";
        viewModel.Reconciliation.SelectedTotal.Should().Be(0m);

        viewModel.SelectAllMatching();

        viewModel.Reconciliation.SelectedTotal.Should().Be(1820000m);
        viewModel.Reconciliation.BalanceState.Should().Be(Enum_ReceivingBatchBalanceState.Balanced);
    }

    [Fact]
    public async Task SelectAllMatching_ShouldDropTheAcknowledgement_WhenTheSelectionGrowsBeyondThePage()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );
        viewModel.Loads[0].IsSelected = true;
        viewModel.Loads[1].IsSelected = true;
        viewModel.Loads[2].IsSelected = true;
        viewModel.ExpectedTotalText = "100000";
        viewModel.AcknowledgeReconciliationCommand.Execute(null);
        viewModel.IsAcknowledgementRequired.Should().BeFalse();

        viewModel.SelectAllMatching();

        viewModel.Reconciliation.SelectedTotal.Should().Be(1820000m);
        viewModel.IsAcknowledgementRequired.Should().BeTrue();
    }

    [Fact]
    public async Task ClearSelection_ShouldDropTheAcknowledgement_WhenEveryTickIsClearedAtOnce()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);
        viewModel.ExpectedTotalText = "154540";
        viewModel.AcknowledgeReconciliationCommand.Execute(null);
        viewModel.IsAcknowledgementRequired.Should().BeFalse();

        viewModel.ClearSelection();

        viewModel.IsAcknowledgementRequired.Should().BeTrue();
    }

    [Fact]
    public async Task AcknowledgeReconciliation_ShouldSurviveARefresh_WhenTheComparisonHasNotChanged()
    {
        var viewModel = await CreateViewModelAsync(ticked: 3);
        viewModel.ExpectedTotalText = "154540";
        viewModel.AcknowledgeReconciliationCommand.Execute(null);

        await viewModel.LoadReconciliationToleranceAsync();

        viewModel.IsAcknowledgementRequired.Should().BeFalse();
    }

    [Fact]
    public async Task AcknowledgeReconciliation_ShouldBeDiscarded_WhenAZeroWeightSkidLeavesTheSelection()
    {
        var loads = new List<Model_ReceivingLoad>
        {
            new() { LoadNumber = 1, PartID = "MMC000659", WeightQuantity = 45500m, PackagesPerLoad = 1, InitialLocation = "V-F0-07", IsSelected = true },
            new() { LoadNumber = 2, PartID = "MMC000659", WeightQuantity = 45500m, PackagesPerLoad = 1, InitialLocation = "V-F0-07", IsSelected = true },
            new() { LoadNumber = 3, PartID = "MMC000659", WeightQuantity = 0m, PackagesPerLoad = 1, InitialLocation = "V-F0-07", IsSelected = true },
        };
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(loads);
        viewModel.ExpectedTotalText = "100000";
        viewModel.IsAcknowledgementRequired.Should().BeTrue();
        viewModel.AcknowledgeReconciliationCommand.Execute(null);
        viewModel.IsAcknowledgementRequired.Should().BeFalse();

        viewModel.Loads[2].IsSelected = false;

        viewModel.Reconciliation.SelectedTotal.Should().Be(91000m);
        viewModel.IsAcknowledgementRequired.Should().BeTrue(
            "the acknowledged batch is not the batch on screen"
        );
    }

    private static Task<ViewModel_Receiving_EditMode> CreateViewModelAsync(
        int ticked,
        Mock<IService_ReceivingWorkflow>? workflow = null
    )
    {
        var loads = Enumerable
            .Range(1, ticked)
            .Select(index => new Model_ReceivingLoad
            {
                LoadNumber = index,
                PartID = "MMC000659",
                WeightQuantity = 45500m,
                PackagesPerLoad = 1,
                InitialLocation = "V-F0-07",
                IsSelected = true,
            })
            .ToList();

        return TestSupport_EditModeViewModelFactory.CreateAsync(loads, workflow: workflow);
    }
}
