using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Reprint.Models;
using MTM_Receiving_Application.Module_Reprint.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Volvo.Contracts;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reprint.ViewModels;

/// <summary>
/// The dunnage and Volvo reprint pages host the one print control and name their scope, and both print
/// their own tag from the application now that T107 and T109 have landed their layouts. The LABELVIEW path
/// stays offered beside the native print (FR-054, FR-067).
/// </summary>
public sealed class ViewModel_Reprint_LabelViewScopeTests
{
    [Fact]
    public void PrintControl_ShouldNameTheSelectedBatch_WhenTheDunnagePageHostsIt()
    {
        var viewModel = CreateDunnage();

        viewModel.PrintControl.ScopeName.Should().Be("Selected reprint batch");
        viewModel.PrintControl.PrimaryLabel.Should().Be("Print");
    }

    [Fact]
    public void PrintControl_ShouldNameTheSelectedBatch_WhenTheVolvoPageHostsIt()
    {
        var viewModel = CreateVolvo();

        viewModel.PrintControl.ScopeName.Should().Be("Selected reprint batch");
        viewModel.PrintControl.PrimaryLabel.Should().Be("Print");
    }

    [Fact]
    public void PrintControl_ShouldOfferTheNativePrint_WhenTheDunnagePageHasItsOwnTag()
    {
        var viewModel = CreateDunnage(new Mock<IService_LabelPrinting>().Object);

        // The dunnage tag has an application layout from T107, so the page prints it itself.
        viewModel.ShowsLabelPrintActions.Should().BeTrue();
        viewModel
            .PrintControl.MenuItems.Should()
            .Contain(item => item.Label == "Open the label file in LABELVIEW");
    }

    [Fact]
    public void PrintControl_ShouldOfferTheNativePrint_WhenTheVolvoPageHasItsOwnTag()
    {
        var viewModel = CreateVolvo(new Mock<IService_LabelPrinting>().Object);

        // The Volvo tag has an application layout from T108, so the page prints it itself and still
        // offers the label file beside it.
        viewModel.ShowsLabelPrintActions.Should().BeTrue();
        viewModel
            .PrintControl.MenuItems.Should()
            .Contain(item => item.Label == "Open the label file in LABELVIEW");
    }

    [Fact]
    public void PrintControl_ShouldOfferNoNativePrint_WhenThePageHasNoLabelPrinterService()
    {
        var viewModel = CreateVolvo();

        // Without the printing service the page cannot claim a job it never sends.
        viewModel.ShowsLabelPrintActions.Should().BeFalse();
        viewModel
            .PrintControl.MenuItems.Should()
            .Contain(item => item.Label == "Open the label file in LABELVIEW");
    }

    private static ViewModel_Reprint_Dunnage CreateDunnage(
        IService_LabelPrinting? labelPrinting = null
    )
    {
        var reprintService = new Mock<IService_Reprint_Dunnage>();
        reprintService
            .Setup(service => service.GetReprintHistoryAsync(It.IsAny<Model_ReprintHistoryFilter>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReprintHistoryRow>()));

        return new ViewModel_Reprint_Dunnage(
            reprintService.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            SettingsCore().Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_ReprintBatchHandoff>().Object,
            new Mock<IService_LabelViewLauncher>().Object,
            new Mock<IService_ReceivingLabelPathResolver>().Object,
            labelPrinting
        );
    }

    private static ViewModel_Reprint_Volvo CreateVolvo(
        IService_LabelPrinting? labelPrinting = null
    )
    {
        var reprintService = new Mock<IService_Reprint_Volvo>();
        reprintService
            .Setup(service => service.GetReprintHistoryAsync(It.IsAny<Model_ReprintHistoryFilter>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReprintHistoryRow>()));

        return new ViewModel_Reprint_Volvo(
            reprintService.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            SettingsCore().Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_ReprintBatchHandoff>().Object,
            new Mock<IService_LabelViewLauncher>().Object,
            new Mock<IService_ReceivingLabelPathResolver>().Object,
            labelPrinting
        );
    }

    private static Mock<IService_SettingsCoreFacade> SettingsCore()
    {
        var settingsCore = new Mock<IService_SettingsCoreFacade>();
        settingsCore
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Failure<Model_SettingsValue>("not configured"));
        settingsCore
            .Setup(service =>
                service.SetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        return settingsCore;
    }
}
