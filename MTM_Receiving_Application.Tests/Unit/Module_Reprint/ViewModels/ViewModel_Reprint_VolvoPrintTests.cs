using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Reprint.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Volvo.Contracts;
using MTM_Receiving_Application.Module_Volvo.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reprint.ViewModels;

public sealed class ViewModel_Reprint_VolvoPrintTests
{
    private const int s_operatorEmployeeNumber = 4321;

    [Fact]
    public void ShowsLabelPrintActions_ShouldBeTrue_WhenLabelPrinterIsAvailable()
    {
        var vm = CreateViewModel();

        vm.ShowsLabelPrintActions.Should().BeTrue();
    }

    [Fact]
    public async Task ActivateAsync_ShouldNameTheSharedQueueCount_WhenOtherOperatorsHaveTagsWaiting()
    {
        var vm = CreateViewModel(
            queued: (Model_VolvoGeneratedLabelData[])[Row(s_operatorEmployeeNumber, 1), Row(9999, 2), Row(9999, 3)]
        );

        await vm.ActivateAsync();

        vm.SharedQueueScopeText.Should().Contain("3");
        vm.CanPrintQueuedLabels.Should().BeFalse();
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldPrintOnlyTheOperatorsTags_WhenTheQueueHoldsAColleaguesRows()
    {
        IReadOnlyList<Model_VolvoLabelContent>? printed = null;
        var vm = CreateViewModel(
            queued: (Model_VolvoGeneratedLabelData[])[Row(s_operatorEmployeeNumber, 1), Row(9999, 2)],
            print: tags =>
            {
                printed = tags;
                return Task.FromResult(SentJob(tags.Count));
            }
        );

        await vm.ActivateAsync();
        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        printed.Should().NotBeNull();
        printed!.Should().ContainSingle();
        printed[0].EmployeeNumber.Should().Be(s_operatorEmployeeNumber);
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldPrintNothing_WhenTheOperatorHasNoQueuedTags()
    {
        var printCalled = false;
        var vm = CreateViewModel(
            queued: (Model_VolvoGeneratedLabelData[])[Row(9999, 1)],
            print: _ =>
            {
                printCalled = true;
                return Task.FromResult(SentJob(1));
            }
        );

        await vm.ActivateAsync();
        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        printCalled.Should().BeFalse();
        vm.StatusMessage.Should().Contain("no queued Volvo labels");
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldReportTheReason_WhenThePrinterRefusesTheJob()
    {
        var vm = CreateViewModel(
            queued: (Model_VolvoGeneratedLabelData[])[Row(s_operatorEmployeeNumber, 1)],
            print: _ => Task.FromResult(FailedJob("No printer installed."))
        );

        await vm.ActivateAsync();
        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        vm.StatusMessage.Should().Contain("No printer installed.");
    }

    private static Model_VolvoGeneratedLabelData Row(int? employeeNumber, int skidNumber) =>
        new()
        {
            Id = skidNumber,
            ShipmentId = 7,
            ShipmentNumber = 40021,
            ShipmentDate = new DateTime(2026, 12, 7),
            PartNumber = "TEST-23-12729-008",
            Quantity = 1250,
            SkidNumber = skidNumber,
            TotalSkids = 2,
            PartDescription = "TEST-Coil",
            EmployeeNumber = employeeNumber,
            CreatedAt = new DateTime(2026, 12, 8, 8, 15, 0),
            UpdatedAt = new DateTime(2026, 12, 8, 8, 15, 0),
        };

    private static ViewModel_Reprint_Volvo CreateViewModel(
        IReadOnlyList<Model_VolvoGeneratedLabelData>? queued = null,
        Func<IReadOnlyList<Model_VolvoLabelContent>, Task<Model_PrintJobResult>>? print = null,
        bool withLabelPrinting = true,
        int operatorEmployeeNumber = s_operatorEmployeeNumber
    )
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

        var reprintService = new Mock<IService_Reprint_Volvo>();
        reprintService
            .Setup(service => service.GetReprintHistoryAsync(It.IsAny<Model_ReprintHistoryFilter>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReprintHistoryRow>()));
        reprintService
            .Setup(service => service.GetQueuedLabelsAsync())
            .Returns(() =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(new List<Model_VolvoGeneratedLabelData>(
                        queued ?? (Model_VolvoGeneratedLabelData[])[]
                    ))
                )
            );
        reprintService
            .Setup(service => service.ReprintAsync(It.IsAny<IReadOnlyList<string>>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ReprintBatchResult()));

        var labelPrintingService = new Mock<IService_LabelPrinting>();
        labelPrintingService
            .Setup(service =>
                service.PreviewVolvoLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_VolvoLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_VolvoLabelContent> tags, IntPtr _, CancellationToken _) =>
                    print?.Invoke(tags) ?? Task.FromResult(SentJob(tags.Count))
            );

        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_UserSession(
                    new Model_User { EmployeeNumber = operatorEmployeeNumber }
                )
            );

        return new ViewModel_Reprint_Volvo(
            reprintService.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            settingsCore.Object,
            sessionManager.Object,
            new Mock<IService_ReprintBatchHandoff>().Object,
            withLabelPrinting ? labelPrintingService.Object : null
        );
    }

    private static Model_PrintJobResult SentJob(int tagCount) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrinterName = "Volvo Printer",
            PageCount = tagCount,
        };

    private static Model_PrintJobResult FailedJob(string message) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Failed,
            PrinterName = "Volvo Printer",
            Message = message,
        };
}
