using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers selection mechanics: ticking across pages, the header checkbox boundary, and every case
/// where a tick must be dropped rather than changed while the operator cannot see the row.
/// </summary>
public sealed class ViewModel_Receiving_EditModeSelectionTests
{
    [Fact]
    public async Task IsSelected_ShouldSurvivePaging_WhenRowsAreTickedOnTwoPages()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );

        viewModel.Loads[0].IsSelected = true;
        viewModel.Loads[1].IsSelected = true;
        viewModel.NextPageCommand.Execute(null);
        viewModel.Loads[0].IsSelected = true;
        viewModel.PreviousPageCommand.Execute(null);

        viewModel.SelectionSummary.Count.Should().Be(3);
        viewModel.Loads.Take(2).Should().OnlyContain(load => load.IsSelected);
    }

    [Fact]
    public async Task HeaderCheckbox_ShouldSelectOnlyTheVisiblePage_WhenPressed()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );

        viewModel.IsPageSelectionChecked = true;

        viewModel.SelectionSummary.Count.Should().Be(20);
        viewModel.Loads.Should().OnlyContain(load => load.IsSelected);
    }

    [Fact]
    public async Task IsSelected_ShouldBeCleared_WhenAFilterHidesTheRow()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );
        viewModel.Loads[0].IsSelected = true;
        viewModel.Loads[0].PartID = "MMC000767";

        viewModel.SearchText = "MMC000659";

        viewModel.Loads[0].IsSelected.Should().BeFalse();
        viewModel.SelectionSummary.Count.Should().Be(0);
    }

    [Fact]
    public async Task IsSelected_ShouldBeCleared_WhenTheDataIsReloaded()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );
        viewModel.Loads[0].IsSelected = true;

        await viewModel.LoadFromCurrentMemoryCommand.ExecuteAsync(null);

        viewModel.SelectionSummary.Count.Should().Be(0);
    }

    [Fact]
    public async Task IsSelected_ShouldBeDropped_WhenASelectedSkidIsRemoved()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );
        viewModel.Loads[0].IsSelected = true;
        viewModel.Loads[1].IsSelected = true;

        await viewModel.RemoveRowCommand.ExecuteAsync(null);

        viewModel.SelectionSummary.Count.Should().Be(0);
        viewModel.Loads.Should().NotContain(load => load.LoadNumber == 1);
    }

    [Fact]
    public async Task IsSelected_ShouldStayFalse_WhenARowBelongsToAnotherUser()
    {
        var loads = TestSupport_EditModeViewModelFactory.FortyLoads();
        loads.ForEach(load =>
        {
            load.EmployeeNumber = 99;
            load.UserId = "another.user";
        });

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            fullEditModeAccess: false
        );

        viewModel.Loads.Should().BeEmpty("a skid owned by another user is neither visible nor selectable");
        viewModel.SelectionSummary.Count.Should().Be(0);
    }

    [Fact]
    public async Task EditModeRemoveRowText_ShouldUseRemoveRow_WhenNoSkidIsSelected()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );

        viewModel.EditModeRemoveRowText.Should().Be("Remove Row");
    }

    [Fact]
    public async Task EditModeRemoveRowText_ShouldSwitchToRemoveRows_WhenSecondSkidIsSelected()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );

        viewModel.Loads[0].IsSelected = true;
        viewModel.EditModeRemoveRowText.Should().Be("Remove Row");

        viewModel.Loads[1].IsSelected = true;
        viewModel.EditModeRemoveRowText.Should().Be("Remove Rows");

        viewModel.Loads[1].IsSelected = false;
        viewModel.EditModeRemoveRowText.Should().Be("Remove Row");
    }

    [Fact]
    public async Task ToggleRowSelection_ShouldAddAndRemoveOneRow_WhenCalledTwice()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );
        Model_ReceivingLoad row = viewModel.Loads[3];

        viewModel.ToggleRowSelection(row);
        viewModel.SelectionSummary.Count.Should().Be(1);

        viewModel.ToggleRowSelection(row);
        viewModel.SelectionSummary.Count.Should().Be(0);
    }

    [Fact]
    public async Task SelectPageRange_ShouldTickTheRun_WhenGivenTwoPageIndexes()
    {
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads()
        );

        viewModel.SelectPageRange(2, 5);

        viewModel.SelectionSummary.Count.Should().Be(4);
        viewModel.Loads.Skip(2).Take(4).Should().OnlyContain(load => load.IsSelected);
    }
}
