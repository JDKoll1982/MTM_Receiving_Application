using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Reprint.Models;
using MTM_Receiving_Application.Module_Reprint.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reprint.ViewModels;

public sealed class ViewModel_Reprint_ReceivingPrintTests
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
        vm.PrintLabelCommand.CanExecute(null).Should().BeFalse();
        vm.PrintQueuedLabelsNativelyCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task CanPrintQueuedLabels_ShouldBeTrue_WhenAReprintQueuedRows()
    {
        var vm = CreateViewModel();
        await vm.ActivateAsync();

        await QueueFirstRowAsync(vm);

        vm.CanPrintQueuedLabels.Should().BeTrue();
        vm.PrintLabelCommand.CanExecute(null).Should().BeTrue();
        vm.PrintMiniLabelCommand.CanExecute(null).Should().BeTrue();
        vm.PrintQueuedLabelsNativelyCommand.CanExecute(null).Should().BeTrue();
        vm.PrintQueuedLabelsCaption.Should().Contain("1 label is queued");
    }

    [Fact]
    public async Task CanPrintQueuedLabels_ShouldBeFalse_WhenThePageIsResetAfterAQueue()
    {
        var vm = CreateViewModel();
        await vm.ActivateAsync();
        await QueueFirstRowAsync(vm);

        await vm.ResetCommand.ExecuteAsync(null);

        vm.CanPrintQueuedLabels.Should().BeFalse();
        vm.PrintQueuedLabelsNativelyCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldPrintOnlyTheQueuedLoad_WhenTheQueueHoldsOtherOperatorsTags()
    {
        IReadOnlyList<Model_ReceivingLabelContent>? printed = null;
        var queuedLoadId = Guid.NewGuid();

        var vm = CreateViewModel(
            queuedLoads: () =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(
                        new List<Model_ReceivingLoad>
                        {
                            Load(queuedLoadId, "TEST-QUEUED"),
                            Load(Guid.NewGuid(), "TEST-OTHER"),
                        }
                    )
                ),
            print: tags =>
            {
                printed = tags;
                return Task.FromResult(Model_LabelPrintResult.Printed(tags.Count));
            }
        );

        await vm.ActivateAsync();
        await QueueFirstRowAsync(vm, queuedLoadId.ToString());

        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        printed.Should().NotBeNull();
        printed!.Should().ContainSingle();
        printed[0].PartId.Should().Be("TEST-PART");
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldNotPrint_WhenTheQueuedTagIsGoneFromTheQueue()
    {
        var printCalled = false;

        var vm = CreateViewModel(
            queuedLoads: () =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad>())
                ),
            print: _ =>
            {
                printCalled = true;
                return Task.FromResult(Model_LabelPrintResult.Printed(1));
            }
        );

        await vm.ActivateAsync();
        await QueueFirstRowAsync(vm);

        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        printCalled.Should().BeFalse();
        vm.StatusMessage.Should().Contain("no longer in the queue");
    }

    [Fact]
    public async Task PrintQueuedLabelsNativelyAsync_ShouldReportTheReason_WhenThePrinterRefusesTheJob()
    {
        var queuedLoadId = Guid.NewGuid();
        var vm = CreateViewModel(
            queuedLoads: () =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(
                        new List<Model_ReceivingLoad> { Load(queuedLoadId, "TEST-QUEUED") }
                    )
                ),
            print: _ => Task.FromResult(Model_LabelPrintResult.Failed("No printer installed."))
        );

        await vm.ActivateAsync();
        await QueueFirstRowAsync(vm, queuedLoadId.ToString());

        await vm.PrintQueuedLabelsNativelyCommand.ExecuteAsync(null);

        vm.StatusMessage.Should().Contain("No printer installed.");
    }

    private static async Task QueueFirstRowAsync(
        ViewModel_Reprint_Receiving vm,
        string loadId = "load-1"
    )
    {
        vm.HistoryRows[0].Row.LoadId = loadId;
        vm.HistoryRows[0].IsSelected = true;
        await vm.ReprintCommand.ExecuteAsync(null);
    }

    private static Model_ReceivingLoad Load(Guid loadId, string location) =>
        new()
        {
            LoadID = loadId,
            PartID = "TEST-PART",
            PartDescription = "Test Part",
            WeightQuantity = 5,
            InitialLocation = location,
            ReceivedDate = DateTime.Today,
            EmployeeNumber = 1234,
        };

    private static List<Model_ReprintHistoryRow> TestRows() =>
    [
        new()
        {
            HistoryId = "1",
            LoadId = "load-1",
            RecordDate = DateTime.Today,
            Part = "TEST-PART",
            Quantity = 5,
            AlreadyQueued = false,
        },
    ];

    private static ViewModel_Reprint_Receiving CreateViewModel(
        Func<Task<Model_Dao_Result<List<Model_ReceivingLoad>>>>? queuedLoads = null,
        Func<IReadOnlyList<Model_ReceivingLabelContent>, Task<Model_LabelPrintResult>>? print = null,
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

        var reprintService = new Mock<IService_Reprint_Receiving>();
        reprintService
            .Setup(service => service.GetReprintHistoryAsync(It.IsAny<Model_ReprintHistoryFilter>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(TestRows()));
        reprintService
            .Setup(service => service.GetQueuedLabelsAsync())
            .Returns(
                queuedLoads
                    ?? (() =>
                        Task.FromResult(
                            Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad>())
                        ))
            );
        reprintService
            .Setup(service => service.ReprintAsync(It.IsAny<IReadOnlyList<string>>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ReprintBatchResult()));

        var labelPrintingService = new Mock<IService_LabelPrinting>();
        labelPrintingService
            .Setup(service =>
                service.PreviewReceivingLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_ReceivingLabelContent>>(),
                    It.IsAny<IntPtr>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_ReceivingLabelContent> tags, IntPtr _) =>
                    print?.Invoke(tags)
                    ?? Task.FromResult(Model_LabelPrintResult.Printed(tags.Count))
            );

        return new ViewModel_Reprint_Receiving(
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
}
