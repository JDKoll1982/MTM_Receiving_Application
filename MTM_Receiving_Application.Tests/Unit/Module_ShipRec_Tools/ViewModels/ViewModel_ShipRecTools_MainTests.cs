using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.ViewModels;

public sealed class ViewModel_ShipRecTools_MainTests
{
    [Fact]
    public void NavigateToTool_ShouldRegisterHeaderBackAction_WhenToolBecomesActive()
    {
        var navigationServiceMock = new Mock<IService_ShipRecTools_Navigation>();
        var headerBackServiceMock = new Mock<IService_HeaderBackNavigation>();
        navigationServiceMock
            .Setup(service => service.GetToolByKey("OutsideServiceHistory"))
            .Returns(
                new Model_ToolDefinition
                {
                    ToolKey = "OutsideServiceHistory",
                    Title = "Outside Service History",
                }
            );

        var viewModel = CreateViewModel(navigationServiceMock.Object, headerBackServiceMock.Object);

        viewModel.NavigateToTool("OutsideServiceHistory");

        viewModel.IsOutsideServiceHistoryVisible.Should().BeTrue();
        viewModel.IsToolSelectionVisible.Should().BeFalse();
        viewModel.CurrentHeaderTitle.Should().Be("Outside Service History");
        headerBackServiceMock.Verify(
            service => service.RegisterBackAction(It.IsAny<System.Func<Task>>(), "Back to Tools"),
            Times.Once
        );
    }

    [Fact]
    public void ShowToolSelectionCommand_ShouldClearHeaderBackAction_WhenTheToolSelectionIsShown()
    {
        var navigationServiceMock = new Mock<IService_ShipRecTools_Navigation>();
        var headerBackServiceMock = new Mock<IService_HeaderBackNavigation>();
        navigationServiceMock
            .Setup(service => service.GetToolByKey("MaterialAvailabilityBoard"))
            .Returns(
                new Model_ToolDefinition
                {
                    ToolKey = "MaterialAvailabilityBoard",
                    Title = "Stock & Supply",
                }
            );

        var viewModel = CreateViewModel(navigationServiceMock.Object, headerBackServiceMock.Object);

        viewModel.NavigateToTool("MaterialAvailabilityBoard");
        viewModel.ShowToolSelectionCommand.Execute(null);

        viewModel.IsToolSelectionVisible.Should().BeTrue();
        viewModel.CurrentHeaderTitle.Should().Be("Extra Tools");
        headerBackServiceMock.Verify(service => service.ClearBackAction(), Times.Once);
    }

    [Fact]
    public void NavigateToTool_ShouldShowMaterialAvailabilityBoard_WhenToolIsSelected()
    {
        var navigationServiceMock = new Mock<IService_ShipRecTools_Navigation>();
        var headerBackServiceMock = new Mock<IService_HeaderBackNavigation>();
        navigationServiceMock
            .Setup(service => service.GetToolByKey("MaterialAvailabilityBoard"))
            .Returns(
                new Model_ToolDefinition
                {
                    ToolKey = "MaterialAvailabilityBoard",
                    Title = "Stock & Supply",
                }
            );

        var viewModel = CreateViewModel(navigationServiceMock.Object, headerBackServiceMock.Object);

        viewModel.NavigateToTool("MaterialAvailabilityBoard");

        viewModel.IsMaterialAvailabilityBoardVisible.Should().BeTrue();
        viewModel.IsOutsideServiceHistoryVisible.Should().BeFalse();
        viewModel.CurrentHeaderTitle.Should().Be("Stock & Supply");
    }

    [Fact]
    public void NavigateToTool_ShouldShowHeatLotManagement_WhenToolIsSelected()
    {
        var navigationServiceMock = new Mock<IService_ShipRecTools_Navigation>();
        var headerBackServiceMock = new Mock<IService_HeaderBackNavigation>();
        navigationServiceMock
            .Setup(service => service.GetToolByKey("HeatLotManagement"))
            .Returns(
                new Model_ToolDefinition
                {
                    ToolKey = "HeatLotManagement",
                    Title = "Heat / Lot Management",
                }
            );

        var viewModel = CreateViewModel(navigationServiceMock.Object, headerBackServiceMock.Object);

        viewModel.NavigateToTool("HeatLotManagement");

        viewModel.IsHeatLotManagementVisible.Should().BeTrue();
        viewModel.IsMaterialAvailabilityBoardVisible.Should().BeFalse();
        viewModel.IsToolSelectionVisible.Should().BeFalse();
        viewModel.CurrentHeaderTitle.Should().Be("Heat / Lot Management");
        headerBackServiceMock.Verify(
            service => service.RegisterBackAction(It.IsAny<System.Func<Task>>(), "Back to Tools"),
            Times.Once
        );
    }

    [Fact]
    public void ActivatePendingTool_ShouldActivateRequestedTool_WhenNavigationRequestsOne()
    {
        var navigationServiceMock = new Mock<IService_ShipRecTools_Navigation>();
        navigationServiceMock
            .Setup(service => service.ConsumeRequestedTool())
            .Returns("DeliverySchedule");
        navigationServiceMock
            .Setup(service => service.GetToolByKey("DeliverySchedule"))
            .Returns(
                new Model_ToolDefinition
                {
                    ToolKey = "DeliverySchedule",
                    Title = "Delivery Schedule",
                }
            );
        var headerBackServiceMock = new Mock<IService_HeaderBackNavigation>();

        var viewModel = CreateViewModel(
            navigationServiceMock.Object,
            headerBackServiceMock.Object
        );
        viewModel.ActivatePendingTool();

        viewModel.IsDeliveryScheduleVisible.Should().BeTrue();
        viewModel.IsToolSelectionVisible.Should().BeFalse();
        viewModel.CurrentHeaderTitle.Should().Be("Delivery Schedule");
        headerBackServiceMock.Verify(
            service => service.RegisterBackAction(It.IsAny<System.Func<Task>>(), "Back to Tools"),
            Times.Once
        );
    }

    private static ViewModel_ShipRecTools_Main CreateViewModel(
        IService_ShipRecTools_Navigation navigationService,
        IService_HeaderBackNavigation headerBackNavigation
    )
    {
        return new ViewModel_ShipRecTools_Main(
            navigationService,
            headerBackNavigation,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }
}
