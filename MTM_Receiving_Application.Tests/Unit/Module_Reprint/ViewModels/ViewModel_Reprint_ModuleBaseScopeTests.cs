using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Reprint.Models;
using MTM_Receiving_Application.Module_Reprint.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reprint.ViewModels;

/// <summary>
/// The reprint page names the batch it just queued with its count, and the queue it is not going to
/// print is counted on its own name. The two are never added together, because a total would say nothing
/// about how many labels a print action sends (FR-067, FR-068).
/// </summary>
public sealed class ViewModel_Reprint_ModuleBaseScopeTests
{
    [Fact]
    public async Task PrintControl_ShouldNameTheSelectedBatchWithItsCount_WhenAReprintQueuedRows()
    {
        var viewModel = CreateViewModel();
        await viewModel.ActivateAsync();

        await QueueFirstRowAsync(viewModel);

        viewModel.PrintControl.ScopeName.Should().Be("Selected reprint batch");
        viewModel.PrintControl.ScopeCount.Should().Be(1);
        viewModel.QueueScopeCounts.SelectedBatchText.Should().Be("Selected reprint batch (1)");
    }

    [Fact]
    public async Task SharedQueueScope_ShouldNameTheQueueSeparately_WhenOtherOperatorsHaveTagsWaiting()
    {
        // Three of the four queued tags belong to other operators, so the page must report the queue's
        // size without ever treating it as the batch it will print.
        var viewModel = CreateViewModel(sharedQueueCount: 4);
        await viewModel.ActivateAsync();

        await QueueFirstRowAsync(viewModel);

        viewModel.QueueScopeCounts.SelectedBatch.Should().Be(1);
        viewModel.QueueScopeCounts.SharedQueue.Should().Be(4);
        viewModel.SharedQueueScopeText.Should().Be("Shared receiving queue (4)");
        viewModel.HasSharedQueueScope.Should().BeTrue();
        viewModel.PrintControl.ScopeCount.Should().Be(1, "the batch's count is not the queue's count");
    }

    [Fact]
    public async Task QueueScopeCounts_ShouldReportTheReceiptBatchAndQueueSeparately_WhenAllThreeAreKnown()
    {
        var viewModel = CreateViewModel(sharedQueueCount: 4);
        await viewModel.ActivateAsync();
        await QueueFirstRowAsync(viewModel);

        var counts = viewModel.QueueScopeCounts with { ThisReceipt = 2 };

        counts.ThisReceiptText.Should().Be("This receipt (2)");
        counts.SelectedBatchText.Should().Be("Selected reprint batch (1)");
        counts.SharedQueueText.Should().Be("Shared receiving queue (4)");

        // There is no total anywhere on the shape, so a panel cannot present one by accident.
        typeof(Model_ReceivingQueueScopeCounts)
            .GetProperties()
            .Should()
            .NotContain(
                property =>
                    property.Name.Contains("Total", StringComparison.OrdinalIgnoreCase)
                    || property.Name.Contains("Sum", StringComparison.OrdinalIgnoreCase)
            );
    }

    [Fact]
    public void SharedQueueScope_ShouldBeHidden_WhenNothingIsWaitingInTheQueue()
    {
        var viewModel = CreateViewModel(sharedQueueCount: 0);

        viewModel.HasSharedQueueScope.Should().BeFalse();
        viewModel.QueueScopeCounts.SharedQueueText.Should().Be("Shared receiving queue (0)");
    }

    private static async Task QueueFirstRowAsync(ViewModel_Reprint_Receiving viewModel)
    {
        viewModel.HistoryRows[0].Row.LoadId = "TEST-LOAD-1";
        viewModel.HistoryRows[0].IsSelected = true;
        await viewModel.ReprintCommand.ExecuteAsync(null);
    }

    private static ViewModel_Reprint_Receiving CreateViewModel(int sharedQueueCount = 0)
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
            .ReturnsAsync(Model_Dao_Result_Factory.Success(Rows()));
        reprintService
            .Setup(service => service.GetEnabledLotMarkingPartsAsync())
            .ReturnsAsync(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        reprintService
            .Setup(service => service.GetQueuedLabelsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    Enumerable
                        .Range(1, sharedQueueCount)
                        .Select(_ => new Model_ReceivingLoad
                        {
                            LoadID = Guid.NewGuid(),
                            PartID = "TEST-PART-1",
                            PoNumber = "TEST-PO-1",
                        })
                        .ToList()
                )
            );
        reprintService
            .Setup(service =>
                service.ReprintAsync(It.IsAny<IReadOnlyList<string>>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new Model_ReprintBatchResult()));

        return new ViewModel_Reprint_Receiving(
            reprintService.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            settingsCore.Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_ReprintBatchHandoff>().Object
        );
    }

    private static List<Model_ReprintHistoryRow> Rows() =>
        [
            new()
            {
                LoadId = "TEST-LOAD-1",
                Part = "TEST-PART-1",
                Reference = "TEST-PO-1",
                Quantity = 5,
                AlreadyQueued = false,
            },
        ];
}
