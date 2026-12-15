using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

public sealed class ViewModel_Receiving_BlankLabelDialogTests
{
    [Fact]
    public void Constructor_ShouldDefaultToReceivingWithOneLabel_WhenDialogOpens()
    {
        var viewModel = new ViewModel_Receiving_BlankLabelDialog();

        viewModel.BlankLabelType.Should().Be("Receiving");
        viewModel.NumberOfLabelsValue.Should().Be(1);
        viewModel.NumberOfLabels.Should().Be(1);
        viewModel.IsPrintEnabled.Should().BeTrue();
    }

    [Fact]
    public void NumberOfLabels_ShouldClampRequestedCount_WhenCountIsOutsideRange()
    {
        var viewModel = new ViewModel_Receiving_BlankLabelDialog();

        viewModel.NumberOfLabelsValue = 0;
        viewModel.NumberOfLabels.Should().Be(1);

        viewModel.NumberOfLabelsValue = 999;
        viewModel.NumberOfLabels.Should().Be(50);
    }

    [Fact]
    public void IsPrintEnabled_ShouldBeFalse_WhenTypeIsBlank()
    {
        var viewModel = new ViewModel_Receiving_BlankLabelDialog
        {
            BlankLabelType = "   ",
        };

        viewModel.IsPrintEnabled.Should().BeFalse();
    }
}
