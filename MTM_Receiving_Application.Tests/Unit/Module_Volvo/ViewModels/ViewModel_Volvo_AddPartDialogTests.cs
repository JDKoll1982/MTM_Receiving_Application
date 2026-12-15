using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Volvo.Models;
using MTM_Receiving_Application.Module_Volvo.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Volvo.ViewModels;

public sealed class ViewModel_Volvo_AddPartDialogTests
{
    [Fact]
    public void Initialize_ShouldOrderPartsAlphabetically_WhenInputIsUnsorted()
    {
        var viewModel = new ViewModel_Volvo_AddPartDialog();

        viewModel.Initialize(
            (Model_VolvoPart[])[
                new Model_VolvoPart { PartNumber = "V-EMB-2" },
                new Model_VolvoPart { PartNumber = "V-EMB-1" },
                new Model_VolvoPart { PartNumber = "V-EMB-116" },
            ]
        );

        viewModel.FilteredParts.Select(part => part.PartNumber)
            .Should()
            .ContainInOrder("V-EMB-1", "V-EMB-116", "V-EMB-2");
    }

    [Fact]
    public void SearchText_ShouldFilterByPartNumber_WhenSearchChanges()
    {
        var viewModel = new ViewModel_Volvo_AddPartDialog();
        viewModel.Initialize(
            (Model_VolvoPart[])[
                new Model_VolvoPart { PartNumber = "V-EMB-1" },
                new Model_VolvoPart { PartNumber = "V-EMB-116" },
                new Model_VolvoPart { PartNumber = "V-EMB-2" },
            ]
        );

        viewModel.SearchText = "116";

        viewModel.FilteredParts.Should().ContainSingle();
        viewModel.FilteredParts[0].PartNumber.Should().Be("V-EMB-116");
    }

    [Fact]
    public void TryValidate_ShouldRejectSkidCount_WhenTextIsNotPositiveWholeNumber()
    {
        var viewModel = new ViewModel_Volvo_AddPartDialog();
        viewModel.Initialize((Model_VolvoPart[])[new Model_VolvoPart { PartNumber = "V-EMB-1" }]);
        viewModel.SelectedPart = viewModel.FilteredParts[0];
        viewModel.ReceivedSkidsText = "0";

        bool valid = viewModel.TryValidate(out _, out _);

        valid.Should().BeFalse();
        viewModel.HasErrorMessage.Should().BeTrue();
        viewModel.ErrorMessage.Should().Contain("greater than 0");
    }

    [Fact]
    public void TryValidate_ShouldReturnTrue_WhenSelectionAndSkidCountAreValid()
    {
        var viewModel = new ViewModel_Volvo_AddPartDialog();
        viewModel.Initialize((Model_VolvoPart[])[new Model_VolvoPart { PartNumber = "V-EMB-1" }]);
        viewModel.SelectedPart = viewModel.FilteredParts[0];
        viewModel.ReceivedSkidsText = "12";

        bool valid = viewModel.TryValidate(out var selectedPart, out var skidCount);

        valid.Should().BeTrue();
        selectedPart.Should().NotBeNull();
        skidCount.Should().Be(12);
        viewModel.HasErrorMessage.Should().BeFalse();
    }
}
