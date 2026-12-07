using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers the selection bar: what it shows, how a single value differs from a count, and the
/// difference between a ticked row and a row carrying a pending change.
/// </summary>
public sealed class ViewModel_Receiving_EditModeSelectionSummaryTests
{
    [Fact]
    public async Task HasSelection_ShouldBeTrue_WhenOneOrMoreSkidsAreTicked()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );

        viewModel.HasSelection.Should().BeFalse();

        viewModel.Loads[0].IsSelected = true;

        viewModel.HasSelection.Should().BeTrue();
    }

    [Fact]
    public async Task SelectionCountText_ShouldShowTheCountAndCombinedWeight_WhenSeveralAreTicked()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads(weight: 45500m)
        );
        viewModel.Loads[0].IsSelected = true;
        viewModel.Loads[1].IsSelected = true;
        viewModel.Loads[2].IsSelected = true;

        viewModel.SelectionCountText.Should().Contain("3");
        viewModel.SelectionCountText.Should().Contain("136,500");
    }

    [Fact]
    public async Task SelectionSummary_ShouldCountAZeroWeightSkid_WhenItIsTicked()
    {
        var loads = TestSupport_EditModeViewModelFactory.FortyLoads(weight: 45500m);
        loads[1].WeightQuantity = 0m;
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(loads);

        viewModel.Loads[0].IsSelected = true;
        viewModel.Loads[1].IsSelected = true;

        viewModel.SelectionSummary.Count.Should().Be(2);
        viewModel.SelectionSummary.CombinedTotal.Should().Be(45500m);
    }

    [Fact]
    public async Task SelectionPartsText_ShouldBeTheValueWhenOne_AndACountWhenSeveral()
    {
        var loads = TestSupport_EditModeViewModelFactory.FortyLoads();
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(loads);

        viewModel.Loads[0].IsSelected = true;
        viewModel.SelectionPartsText.Should().Be("MMC000659");

        viewModel.Loads[1].IsSelected = true;
        viewModel.Loads[1].PartID = "MMC000767";
        viewModel.SelectionPartsText.Should().Contain("2");
    }

    [Fact]
    public async Task SelectionLocationsText_ShouldBeTheValueWhenOne_AndACountWhenSeveral()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );

        viewModel.Loads[0].IsSelected = true;
        viewModel.SelectionLocationsText.Should().Be("V-F0-07");

        viewModel.Loads[1].IsSelected = true;
        viewModel.Loads[1].InitialLocation = "V-F0-09";
        viewModel.SelectionLocationsText.Should().Contain("2");
    }

    [Fact]
    public async Task SelectAllMatchingDescription_ShouldStateTheRowCount_WhenRowsCanBeAdded()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );
        viewModel.Loads[0].IsSelected = true;

        viewModel.SelectAllMatchingCount.Should().Be(39);
        viewModel.SelectAllMatchingDescription.Should().Contain("39");
    }

    [Fact]
    public async Task HasPendingBatchChange_ShouldStayIndependentOfIsSelected_WhenBothAreSet()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );
        Model_ReceivingLoad pendingRow = viewModel.Loads[0];
        Model_ReceivingLoad tickedRow = viewModel.Loads[1];

        pendingRow.HasPendingBatchChange = true;
        tickedRow.IsSelected = true;

        pendingRow.IsSelected.Should().BeFalse("a pending change is not a selection");
        tickedRow.HasPendingBatchChange.Should().BeFalse("a selection is not a change");
    }

    [Fact]
    public async Task ClearSelection_ShouldDropEveryTick_WhenInvoked()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );
        viewModel.IsPageSelectionChecked = true;

        viewModel.ClearSelectionCommand.Execute(null);

        viewModel.SelectionSummary.Count.Should().Be(0);
        viewModel.HasSelection.Should().BeFalse();
    }

    [Fact]
    public async Task SelectAllMatching_ShouldAddEveryFilteredRow_WhenCalled()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );

        viewModel.SelectAllMatching();

        viewModel.SelectionSummary.Count.Should().Be(40);
        viewModel.Loads.Should().OnlyContain(load => load.IsSelected);
    }
}
