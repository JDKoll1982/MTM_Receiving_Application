using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MediatR;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Views;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Views;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_Shared.Views;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.ViewModels;

public sealed class ViewModel_LabelPrinting_OtherLabelsGateTests
{
    private static ViewModel_LabelPrinting_OtherLabels CreateViewModel(
        Mock<IService_UserSessionManager> sessionManager,
        Mock<IService_ReceivingWorkflow> receivingWorkflow,
        Mock<IService_DunnageWorkflow> dunnageWorkflow,
        Mock<IService_MySQL_Receiving> receivingService,
        Mock<IService_MySQL_Dunnage>? dunnageService = null,
        IService_Window? windowService = null,
        IService_ShipRecTools_Navigation? shipRecToolsNavigation = null
    ) =>
        new(
            new Mock<IService_HeaderBackNavigation>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            windowService: windowService ?? new Mock<IService_Window>().Object,
            sessionManager: sessionManager.Object,
            receivingService: receivingService.Object,
            dunnageService: (dunnageService ?? new Mock<IService_MySQL_Dunnage>()).Object,
            receivingWorkflow: receivingWorkflow.Object,
            dunnageWorkflow: dunnageWorkflow.Object,
            labelPathResolver: new Mock<IService_SettingsLabelPathResolver>().Object,
            mediator: new Mock<IMediator>().Object,
            labelPrinting: new Mock<IService_LabelPrinting>().Object,
            printDocuments: new Mock<IService_LabelPrinting_PrintDocuments>().Object,
            inforVisual: new Mock<IService_InforVisual>().Object,
            masterLabelDialogFactory: () => null!,
            savedLabelsDialogFactory: () => null!,
            lotCodeCardsWindowFactory: () => null!,
            miniPartLabelsWindowFactory: () => null!,
            shipRecToolsNavigation: shipRecToolsNavigation
        );

    private static Mock<IService_UserSessionManager> SignedInSession()
    {
        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_UserSession
                {
                    User = new Model_User
                    {
                        EmployeeNumber = 42,
                        WindowsUsername = "TEST-OPERATOR",
                    },
                }
            );
        return sessionManager;
    }

    private static Model_PrintLabelsItem FindItem(
        ViewModel_LabelPrinting_OtherLabels viewModel,
        string key
    ) => viewModel.Panels.SelectMany(panel => panel.Items).Single(item => item.Key == key);

    private static Mock<IService_MySQL_Receiving> ReceivingWithOneQueuedCardRow()
    {
        var receivingService = new Mock<IService_MySQL_Receiving>();
        var loads = new List<Model_ReceivingLoad>
        {
            new()
            {
                PartID = "TEST-PART",
                HeatLotNumber = "TEST-LOT",
                HeatShapeCode = "S",
                EmployeeNumber = 42,
            },
        };
        receivingService
            .Setup(service => service.GetCurrentLabelDataAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(loads));
        receivingService
            .Setup(service => service.GetLotMarkingEnabledPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlySet<string>>(
                    new HashSet<string>((string[])["TEST-PART"], StringComparer.OrdinalIgnoreCase)
                )
            );
        return receivingService;
    }

    [Fact]
    public void Create_ShouldSplitPanelsIntoTwoOrderedProjections_WhenCalled()
    {
        var viewModel = CreateViewModel(
            new Mock<IService_UserSessionManager>(),
            new Mock<IService_ReceivingWorkflow>(),
            new Mock<IService_DunnageWorkflow>(),
            new Mock<IService_MySQL_Receiving>()
        );

        viewModel.PrimaryPanels.Should().Equal(viewModel.Panels.Take(3));
        viewModel
            .PrimaryPanels.Select(panel => panel.Title)
            .Should()
            .Equal("Location Labels", "Saved & Reprint", "Reporting");
        viewModel.SecondaryPanels.Should().Equal(viewModel.Panels.Skip(3));
        viewModel
            .SecondaryPanels.Select(panel => panel.Title)
            .Should()
            .Equal("Analysis", "Utilities");
        viewModel
            .PrimaryPanels.SelectMany(panel => panel.Items)
            .Should()
            .Equal(viewModel.Panels.Take(3).SelectMany(panel => panel.Items));
        viewModel
            .SecondaryPanels.SelectMany(panel => panel.Items)
            .Should()
            .Equal(viewModel.Panels.Skip(3).SelectMany(panel => panel.Items));
        viewModel.PrimaryPanels.SelectMany(panel => panel.Items).Should().HaveCount(7);
        viewModel.SecondaryPanels.SelectMany(panel => panel.Items).Should().HaveCount(7);
    }

    [Fact]
    public async Task LoadGatesAsync_ShouldDisableSavedDunnageLabels_WhenDunnageQueueEmpty()
    {
        var receivingWorkflow = new Mock<IService_ReceivingWorkflow>();
        receivingWorkflow
            .Setup(service => service.HasActiveLabelDataAsync())
            .ReturnsAsync(true);
        var dunnageWorkflow = new Mock<IService_DunnageWorkflow>();
        dunnageWorkflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);
        var viewModel = CreateViewModel(
            SignedInSession(),
            receivingWorkflow,
            dunnageWorkflow,
            ReceivingWithOneQueuedCardRow()
        );

        await viewModel.LoadGatesAsync();

        var item = FindItem(viewModel, Helper_PrintLabelsCatalog.PrintSavedLabelsDunnageKey);
        item.IsEnabled.Should().BeFalse();
        item.DisabledReason.Should().Be(Helper_PrintLabelsGate.NoDunnageSavedLabelsReason);
    }

    [Theory]
    [InlineData(Helper_PrintLabelsCatalog.DeliveryScheduleKey, "DeliverySchedule")]
    [InlineData(Helper_PrintLabelsCatalog.ReceivingAnalyticsKey, "ReceivingAnalytics")]
    [InlineData(Helper_PrintLabelsCatalog.PartDossierKey, "MaterialAvailabilityBoard")]
    [InlineData(Helper_PrintLabelsCatalog.TransactionSheetKey, "MaterialAvailabilityBoard")]
    public async Task HandleItemAsync_ShouldOpenShipRecToolPage_WhenAnalysisCardIsChosen(
        string key,
        string expectedToolKey
    )
    {
        var windowService = new Mock<IService_Window>();
        windowService
            .Setup(service => service.NavigateToRouteTagAsync("ShipRecToolsPage"))
            .ReturnsAsync(true);
        var shipRecToolsNavigation = new Mock<IService_ShipRecTools_Navigation>();
        var viewModel = CreateViewModel(
            SignedInSession(),
            new Mock<IService_ReceivingWorkflow>(),
            new Mock<IService_DunnageWorkflow>(),
            ReceivingWithOneQueuedCardRow(),
            windowService: windowService.Object,
            shipRecToolsNavigation: shipRecToolsNavigation.Object
        );

        await viewModel.HandleItemAsync(key);

        shipRecToolsNavigation.Verify(
            navigation => navigation.RequestTool(expectedToolKey),
            Times.Once
        );
        windowService.Verify(
            service => service.NavigateToRouteTagAsync("ShipRecToolsPage"),
            Times.Once
        );
    }

    [Fact]
    public async Task LoadGatesAsync_ShouldMarkUnavailable_WhenQueueServiceThrows()
    {
        var receivingWorkflow = new Mock<IService_ReceivingWorkflow>();
        receivingWorkflow
            .Setup(service => service.HasActiveLabelDataAsync())
            .ThrowsAsync(new InvalidOperationException("TEST-FAILURE"));
        var dunnageWorkflow = new Mock<IService_DunnageWorkflow>();
        dunnageWorkflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(true);
        var viewModel = CreateViewModel(
            SignedInSession(),
            receivingWorkflow,
            dunnageWorkflow,
            ReceivingWithOneQueuedCardRow()
        );

        await viewModel.LoadGatesAsync();

        var item = FindItem(viewModel, Helper_PrintLabelsCatalog.PrintSavedLabelsReceivingKey);
        item.IsEnabled.Should().BeFalse();
        item.DisabledReason.Should().Be(Helper_PrintLabelsGate.ServiceUnavailableReason);
    }
}
