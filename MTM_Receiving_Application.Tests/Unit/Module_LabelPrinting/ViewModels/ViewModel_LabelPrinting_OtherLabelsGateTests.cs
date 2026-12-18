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
        Mock<IService_MySQL_Dunnage>? dunnageService = null
    ) =>
        new(
            new Mock<IService_HeaderBackNavigation>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            windowService: new Mock<IService_Window>().Object,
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
            miniPartLabelsWindowFactory: () => null!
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
    public async Task LoadGatesAsync_ShouldDisableSignedInItems_WhenNoSessionExists()
    {
        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager.SetupGet(service => service.CurrentSession).Returns((Model_UserSession?)null);
        var receivingWorkflow = new Mock<IService_ReceivingWorkflow>();
        receivingWorkflow
            .Setup(service => service.HasActiveLabelDataAsync())
            .ReturnsAsync(true);
        var dunnageWorkflow = new Mock<IService_DunnageWorkflow>();
        dunnageWorkflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(true);
        var viewModel = CreateViewModel(
            sessionManager,
            receivingWorkflow,
            dunnageWorkflow,
            ReceivingWithOneQueuedCardRow()
        );

        await viewModel.LoadGatesAsync();

        var master = FindItem(viewModel, Helper_PrintLabelsCatalog.MasterVolvoLabelKey);
        master.IsEnabled.Should().BeFalse();
        master.DisabledReason.Should().Be(Helper_PrintLabelsGate.SignedInRequiredReason);
    }

    [Fact]
    public async Task LoadGatesAsync_ShouldEnableLotCodeCards_WhenQueuedRowNeedsACard()
    {
        var receivingWorkflow = new Mock<IService_ReceivingWorkflow>();
        receivingWorkflow
            .Setup(service => service.HasActiveLabelDataAsync())
            .ReturnsAsync(true);
        var dunnageWorkflow = new Mock<IService_DunnageWorkflow>();
        dunnageWorkflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(true);
        var viewModel = CreateViewModel(
            SignedInSession(),
            receivingWorkflow,
            dunnageWorkflow,
            ReceivingWithOneQueuedCardRow()
        );

        await viewModel.LoadGatesAsync();

        FindItem(viewModel, Helper_PrintLabelsCatalog.LotCodeCardsKey).IsEnabled.Should().BeTrue();
        FindItem(viewModel, Helper_PrintLabelsCatalog.MasterVolvoLabelKey)
            .IsEnabled.Should()
            .BeTrue();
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
