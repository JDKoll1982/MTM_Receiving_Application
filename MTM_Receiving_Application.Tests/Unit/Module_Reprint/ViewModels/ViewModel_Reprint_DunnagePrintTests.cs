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
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Reprint.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reprint.ViewModels;

public sealed class ViewModel_Reprint_DunnagePrintTests
{
    [Fact]
    public void ShowsLabelPrintActions_ShouldBeTrue_WhenLabelPrinterIsAvailable()
    {
        var vm = CreateViewModel();

        vm.ShowsLabelPrintActions.Should().BeTrue();
    }

    [Fact]
    public void ShowsLabelPrintActions_ShouldBeFalse_WhenLabelPrinterIsMissing()
    {
        var vm = CreateViewModel(withLabelPrinting: false);

        vm.ShowsLabelPrintActions.Should().BeFalse();
    }

    [Fact]
    public async Task CanPrintQueuedLabels_ShouldBeFalse_WhenNothingHasBeenQueued()
    {
        var vm = CreateViewModel();
        await vm.ActivateAsync();

        vm.CanPrintQueuedLabels.Should().BeFalse();
        vm.PrintQueuedLabelsNativelyCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task CanPrintQueuedLabels_ShouldBeTrue_WhenAReprintQueuedARow()
    {
        var vm = CreateViewModel(queueCount: 1);
        await vm.ActivateAsync();

        await QueueFirstRowAsync(vm);

        vm.CanPrintQueuedLabels.Should().BeTrue();
        vm.PrintQueuedLabelsNativelyCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task ActivateAsync_ShouldNameTheSharedQueueCount_WhenOtherOperatorsHaveTagsWaiting()
    {
        var vm = CreateViewModel(queueCount: 4);

        await vm.ActivateAsync();

        // The queue holds every operator's tags, so it is counted on its own name and never printed.
        vm.SharedQueueScopeText.Should().Contain("4");
        vm.CanPrintQueuedLabels.Should().BeFalse();
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldPrintOnlyTheQueuedLoad_WhenTheQueueHoldsOtherOperatorsTags()
    {
        IReadOnlyList<Model_DunnageLabelContent>? printed = null;
        var queuedLoadId = Guid.NewGuid();

        var vm = CreateViewModel(
            queued: () =>
                new List<Model_DunnageLoad>
                {
                    Load(queuedLoadId, "TEST-QUEUED"),
                    Load(Guid.NewGuid(), "TEST-OTHER"),
                },
            print: tags =>
            {
                printed = tags;
                return Task.FromResult(SentJob(tags.Count));
            }
        );

        await vm.ActivateAsync();
        await QueueFirstRowAsync(vm, queuedLoadId.ToString());

        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        printed.Should().NotBeNull();
        printed!.Should().ContainSingle();
        printed[0].PoNumber.Should().Be("TEST-QUEUED");
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldNumberTheTags_WhenTwoOfItsOwnRowsAreQueued()
    {
        IReadOnlyList<Model_DunnageLabelContent>? printed = null;
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        var vm = CreateViewModel(
            queued: () =>
                new List<Model_DunnageLoad> { Load(first, "TEST-1"), Load(second, "TEST-2") },
            print: tags =>
            {
                printed = tags;
                return Task.FromResult(SentJob(tags.Count));
            }
        );

        await vm.ActivateAsync();
        await QueueAllRowsAsync(vm, first.ToString(), second.ToString());

        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        printed.Should().NotBeNull();
        printed!.Should().HaveCount(2);
        printed.Select(tag => tag.LabelSequence).Should().BeEquivalentTo([1, 2]);
        printed.Select(tag => tag.LabelTotal).Should().OnlyContain(total => total == 2);
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldNotPrint_WhenTheQueuedTagIsGoneFromTheQueue()
    {
        var printCalled = false;

        var vm = CreateViewModel(
            queued: () => new List<Model_DunnageLoad>(),
            print: _ =>
            {
                printCalled = true;
                return Task.FromResult(SentJob(1));
            }
        );

        await vm.ActivateAsync();
        await QueueFirstRowAsync(vm);
        // The row was queued, so the control is offered; the queue no longer holds it.
        vm.HistoryRows[0].Row.LoadId = "load-1";

        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        printCalled.Should().BeFalse();
        vm.StatusMessage.Should().Contain("no longer in the queue");
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldReportTheReason_WhenThePrinterRefusesTheJob()
    {
        var queuedLoadId = Guid.NewGuid();
        var vm = CreateViewModel(
            queued: () => new List<Model_DunnageLoad> { Load(queuedLoadId, "TEST-QUEUED") },
            print: _ => Task.FromResult(FailedJob("No printer installed."))
        );

        await vm.ActivateAsync();
        await QueueFirstRowAsync(vm, queuedLoadId.ToString());

        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        vm.StatusMessage.Should().Contain("No printer installed.");
    }

    private static async Task QueueFirstRowAsync(
        ViewModel_Reprint_Dunnage vm,
        string loadId = "load-1"
    )
    {
        vm.HistoryRows[0].Row.LoadId = loadId;
        vm.HistoryRows[0].IsSelected = true;
        await vm.ReprintCommand.ExecuteAsync(null);
    }

    private static Task QueueAllRowsAsync(ViewModel_Reprint_Dunnage vm, params string[] loadIds)
    {
        for (var index = 0; index < loadIds.Length; index++)
        {
            vm.HistoryRows[index].Row.LoadId = loadIds[index];
            vm.HistoryRows[index].IsSelected = true;
        }

        return vm.ReprintCommand.ExecuteAsync(null);
    }

    private static Model_DunnageLoad Load(Guid loadId, string poNumber) =>
        new()
        {
            LoadUuid = loadId,
            PartId = "TEST-PART",
            TypeName = "Test Type",
            Quantity = 5,
            QuantityType = "Skid",
            PoNumber = poNumber,
            Location = "TEST-LOCATION",
            ReceivedDate = DateTime.Today,
            EmployeeNumber = 1234,
        };

    private static List<Model_ReprintHistoryRow> TestRows() =>
    [
        new()
        {
            HistoryId = "load-1",
            LoadId = "load-1",
            RecordDate = DateTime.Today,
            Part = "TEST-PART",
            Quantity = 5,
            AlreadyQueued = false,
        },
        new()
        {
            HistoryId = "load-2",
            LoadId = "load-2",
            RecordDate = DateTime.Today,
            Part = "TEST-PART",
            Quantity = 5,
            AlreadyQueued = false,
        },
    ];

    private static ViewModel_Reprint_Dunnage CreateViewModel(
        int queueCount = 0,
        Func<List<Model_DunnageLoad>>? queued = null,
        Func<IReadOnlyList<Model_DunnageLabelContent>, Task<Model_PrintJobResult>>? print = null,
        bool withLabelPrinting = true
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

        var reprintService = new Mock<IService_Reprint_Dunnage>();
        reprintService
            .Setup(service => service.GetReprintHistoryAsync(It.IsAny<Model_ReprintHistoryFilter>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(TestRows()));
        reprintService
            .Setup(service => service.GetQueuedLabelsAsync())
            .Returns(() =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(
                        queued?.Invoke() ?? FillQueue(queueCount)
                    )
                )
            );
        reprintService
            .Setup(service => service.ReprintAsync(It.IsAny<IReadOnlyList<string>>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ReprintBatchResult()));

        var labelPrintingService = new Mock<IService_LabelPrinting>();
        labelPrintingService
            .Setup(service =>
                service.PreviewDunnageLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_DunnageLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_DunnageLabelContent> tags, IntPtr _, CancellationToken _) =>
                    print?.Invoke(tags) ?? Task.FromResult(SentJob(tags.Count))
            );

        return new ViewModel_Reprint_Dunnage(
            reprintService.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            settingsCore.Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_ReprintBatchHandoff>().Object,
            new Mock<IService_LabelViewLauncher>().Object,
            new Mock<IService_ReceivingLabelPathResolver>().Object,
            withLabelPrinting ? labelPrintingService.Object : null
        );
    }

    /// <summary>
    /// The shared queue always holds the row a reprint just queued, because the queue is what the page
    /// prints from. Anything else it holds belongs to another operator and must not print.
    /// </summary>
    private static List<Model_DunnageLoad> FillQueue(int count)
    {
        var loads = new List<Model_DunnageLoad>
        {
            Load(new Guid("00000000-0000-0000-0000-000000000001"), "TEST-QUEUED"),
        };

        for (var index = 1; index < count; index++)
        {
            loads.Add(Load(Guid.NewGuid(), "TEST-OTHER"));
        }

        return loads;
    }

    private static Model_PrintJobResult SentJob(int tagCount) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrinterName = "Dunnage Printer",
            PageCount = tagCount,
        };

    private static Model_PrintJobResult FailedJob(string message) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Failed,
            PrinterName = "Dunnage Printer",
            Message = message,
        };
}
