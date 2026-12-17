using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.ViewModels;

public sealed class ViewModel_LabelPrinting_RackLabelTests
{
    private static ViewModel_LabelPrinting_RackLabel CreateViewModel(
        Mock<IService_LabelRack> rack,
        Mock<IService_LabelPrinting>? printing = null
    ) =>
        new(
            rack.Object,
            (printing ?? new Mock<IService_LabelPrinting>()).Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );

    [Fact]
    public async Task ValidateRangeAsync_ShouldSwapBoundsAndBuildThreeRows_WhenEveryLocationExists()
    {
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service =>
                service.ValidateLocationsAsync(
                    It.IsAny<IReadOnlyList<string>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_RackLabelLocationRow>>(
                    (Model_RackLabelLocationRow[])
                        [
                            new("DC-E1-10", true),
                            new("DC-E1-11", true),
                            new("DC-E1-12", true),
                        ]
                )
            );
        var viewModel = CreateViewModel(rack);
        viewModel.StartLocation = "dc-e1-12";
        viewModel.StopLocation = "DC-E1-10";

        await viewModel.ValidateRangeAsync();

        viewModel.StartLocation.Should().Be("DC-E1-10");
        viewModel.StopLocation.Should().Be("DC-E1-12");
        viewModel
            .Rows.Select(row => row.Location)
            .Should()
            .Equal("DC-E1-10", "DC-E1-11", "DC-E1-12");
        viewModel.Rows.Should().OnlyContain(row => row.Exists);
        viewModel.CanPreview.Should().BeTrue();
        viewModel.SummaryText.Should().Contain("3 labels");
    }

    [Fact]
    public async Task ValidateRangeAsync_ShouldBlockPreviewAndNameTheMissingLocations_WhenARowIsMissing()
    {
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service =>
                service.ValidateLocationsAsync(
                    It.IsAny<IReadOnlyList<string>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_RackLabelLocationRow>>(
                    (Model_RackLabelLocationRow[])
                        [
                            new("DC-E1-10", true),
                            new("DC-E1-11", false),
                            new("DC-E1-12", true),
                        ]
                )
            );
        var viewModel = CreateViewModel(rack);
        viewModel.StartLocation = "DC-E1-10";
        viewModel.StopLocation = "DC-E1-12";

        await viewModel.ValidateRangeAsync();

        viewModel.CanPreview.Should().BeFalse();
        viewModel.ErrorMessage.Should().Contain("DC-E1-11");
        viewModel.Rows.Single(row => row.Location == "DC-E1-11").StatusText.Should().Be("Missing");
    }

    [Fact]
    public async Task ValidateRangeAsync_ShouldRefuseDifferentPrefixes_WhenTheBoundsDoNotMatch()
    {
        var rack = new Mock<IService_LabelRack>();
        var viewModel = CreateViewModel(rack);
        viewModel.StartLocation = "DC-E1-10";
        viewModel.StopLocation = "DC-E2-12";

        await viewModel.ValidateRangeAsync();

        viewModel.Rows.Should().BeEmpty();
        viewModel.CanPreview.Should().BeFalse();
        viewModel.ErrorMessage.Should().Contain("same rack, bay and height");
        rack.Verify(
            service =>
                service.ValidateLocationsAsync(
                    It.IsAny<IReadOnlyList<string>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ValidateSingleLocationAsync_ShouldEnablePreview_WhenTheLocationExists()
    {
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service =>
                service.ValidateLocationAsync("DC-E1-10", It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow("DC-E1-10", true))
            );
        var viewModel = CreateViewModel(rack);
        viewModel.ModeIndex = ViewModel_LabelPrinting_RackLabel.SingleModeIndex;
        viewModel.SingleLocation = "dce110";

        await viewModel.ValidateSingleLocationAsync();

        viewModel.SingleLocation.Should().Be("DC-E1-10");
        viewModel.Rows.Should().HaveCount(1);
        viewModel.CanPreview.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateSingleLocationAsync_ShouldBlockPreview_WhenTheLocationIsMissing()
    {
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service =>
                service.ValidateLocationAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow("DC-E1-99", false))
            );
        var viewModel = CreateViewModel(rack);
        viewModel.ModeIndex = ViewModel_LabelPrinting_RackLabel.SingleModeIndex;
        viewModel.SingleLocation = "DC-E1-99";

        await viewModel.ValidateSingleLocationAsync();

        viewModel.CanPreview.Should().BeFalse();
        viewModel.SingleLocationError.Should().Contain("not found");
    }

    [Fact]
    public async Task PreviewAsync_ShouldSendEveryRowLocationToThePreview_WhenTheRangeIsValid()
    {
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service =>
                service.ValidateLocationsAsync(
                    It.IsAny<IReadOnlyList<string>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_RackLabelLocationRow>>(
                    (Model_RackLabelLocationRow[])
                        [
                            new("DC-E1-10", true),
                            new("DC-E1-11", true),
                        ]
                )
            );
        var printing = new Mock<IService_LabelPrinting>();
        printing
            .Setup(service =>
                service.PreviewRackLabelsAsync(
                    It.IsAny<IReadOnlyList<string>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });
        var viewModel = CreateViewModel(rack, printing);
        viewModel.StartLocation = "DC-E1-10";
        viewModel.StopLocation = "DC-E1-11";
        await viewModel.ValidateRangeAsync();

        await viewModel.PreviewAsync();

        printing.Verify(
            service =>
                service.PreviewRackLabelsAsync(
                    It.Is<IReadOnlyList<string>>(locations =>
                        locations.SequenceEqual(new[] { "DC-E1-10", "DC-E1-11" })
                    ),
                    IntPtr.Zero,
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }
}
