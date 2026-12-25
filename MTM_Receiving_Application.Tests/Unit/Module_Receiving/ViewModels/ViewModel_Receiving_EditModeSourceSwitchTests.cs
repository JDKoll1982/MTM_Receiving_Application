using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers what switching the edit source leaves behind: the discard prompt when work is pending, the
/// clean state a switch to an empty source must leave, and history browsing that never touches the
/// live receipt draft.
/// </summary>
public sealed class ViewModel_Receiving_EditModeSourceSwitchTests
{
    [Fact]
    public async Task LoadFromCurrentLabelsAsync_ShouldPromptAndKeepThePendingEdit_WhenTheDiscardIsCancelled()
    {
        var sessionLoads = ThreeSessionLoads();
        var labels = CreateLabelsSource(TestSupport_EditModeViewModelFactory.CreateQueueRows(2));
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            sessionLoads,
            mysqlService: labels.Object
        );
        sessionLoads[0].InitialLocation = "V-F0-99";

        var prompted = 0;
        viewModel.ConfirmDiscardPendingEdits = () =>
        {
            prompted++;
            return Task.FromResult(false);
        };

        await viewModel.LoadFromCurrentLabelsCommand.ExecuteAsync(null);

        prompted.Should().Be(1);
        labels.Verify(service => service.GetCurrentLabelDataAsync(), Times.Never);
        viewModel.CurrentDataSource.Should().Be(Enum_DataSourceType.Memory);
        viewModel.Loads.Should().Equal(sessionLoads);
        viewModel.Loads[0].InitialLocation.Should().Be("V-F0-99");
        viewModel.HasUnsavedChanges.Should().BeTrue();
    }

    [Fact]
    public async Task LoadFromCurrentLabelsAsync_ShouldClearThePendingEditAndSelection_WhenTheDiscardIsAccepted()
    {
        var sessionLoads = ThreeSessionLoads();
        var queueRows = TestSupport_EditModeViewModelFactory.CreateQueueRows(2);
        var labels = CreateLabelsSource(queueRows);
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            sessionLoads,
            mysqlService: labels.Object
        );
        sessionLoads[0].InitialLocation = "V-F0-99";
        viewModel.Loads[0].IsSelected = true;
        viewModel.Loads[1].IsSelected = true;
        viewModel.SelectionSummary.Count.Should().Be(2);

        var prompted = 0;
        viewModel.ConfirmDiscardPendingEdits = () =>
        {
            prompted++;
            return Task.FromResult(true);
        };

        await viewModel.LoadFromCurrentLabelsCommand.ExecuteAsync(null);

        prompted.Should().Be(1);
        viewModel.CurrentDataSource.Should().Be(Enum_DataSourceType.CurrentLabels);
        viewModel.Loads.Should().Equal(queueRows);
        viewModel.Loads.Should().NotContain(sessionLoads[0]);
        viewModel.Loads.Should().OnlyContain(load => !load.IsSelected);
        sessionLoads.Should().OnlyContain(load => !load.IsSelected);
        viewModel.SelectionSummary.Count.Should().Be(0);
        viewModel.HasUnsavedChanges.Should().BeFalse();

        await viewModel.SaveCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Be("No changes to save.");
    }

    [Fact]
    public async Task LoadFromCurrentLabelsAsync_ShouldNotPrompt_WhenThereAreNoPendingEdits()
    {
        var queueRows = TestSupport_EditModeViewModelFactory.CreateQueueRows(2);
        var labels = CreateLabelsSource(queueRows);
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            ThreeSessionLoads(),
            mysqlService: labels.Object
        );

        var prompted = 0;
        viewModel.ConfirmDiscardPendingEdits = () =>
        {
            prompted++;
            return Task.FromResult(false);
        };

        await viewModel.LoadFromCurrentLabelsCommand.ExecuteAsync(null);

        prompted.Should().Be(0);
        viewModel.CurrentDataSource.Should().Be(Enum_DataSourceType.CurrentLabels);
        viewModel.Loads.Should().Equal(queueRows);
    }

    [Fact]
    public async Task LoadFromHistoryAsync_ShouldPromptAndKeepTheStagedDeletion_WhenTheDiscardIsCancelled()
    {
        var sessionLoads = ThreeSessionLoads();
        var history = CreateHistorySource(new List<Model_ReceivingLoad>());
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            sessionLoads,
            mysqlService: history.Object
        );
        await TestSupport_EditModeViewModelFactory.StageDeletionAsync(viewModel, sessionLoads[0]);
        viewModel.SearchText = "NO-SUCH-PART";
        viewModel.Loads.Should().BeEmpty();
        viewModel.SaveCommand.CanExecute(null).Should().BeTrue();

        var prompted = 0;
        viewModel.ConfirmDiscardPendingEdits = () =>
        {
            prompted++;
            return Task.FromResult(false);
        };

        await viewModel.LoadFromHistoryCommand.ExecuteAsync(null);

        prompted.Should().Be(1);
        history.Verify(
            service =>
                service.GetAllReceivingLoadsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()),
            Times.Never
        );
        viewModel.CurrentDataSource.Should().Be(Enum_DataSourceType.Memory);
        viewModel.Loads.Should().BeEmpty();
        viewModel.SaveCommand.CanExecute(null).Should().BeTrue();
        viewModel.HasUnsavedChanges.Should().BeTrue();
    }

    [Fact]
    public async Task LoadFromHistoryAsync_ShouldClearTheStagedDeletion_WhenTheDiscardIsAccepted()
    {
        var sessionLoads = ThreeSessionLoads();
        var history = CreateHistorySource(new List<Model_ReceivingLoad>());
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            sessionLoads,
            mysqlService: history.Object
        );
        await TestSupport_EditModeViewModelFactory.StageDeletionAsync(viewModel, sessionLoads[0]);
        viewModel.SearchText = "NO-SUCH-PART";

        var prompted = 0;
        viewModel.ConfirmDiscardPendingEdits = () =>
        {
            prompted++;
            return Task.FromResult(true);
        };

        await viewModel.LoadFromHistoryCommand.ExecuteAsync(null);

        prompted.Should().Be(1);
        viewModel.CurrentDataSource.Should().Be(Enum_DataSourceType.History);
        viewModel.ShowEmptyState.Should().BeTrue();
        viewModel.HasUnsavedChanges.Should().BeFalse();
        viewModel.SaveCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task LoadFromHistoryAsync_ShouldShowTheEmptyStateAndDisableSave_WhenTheSourceHasNoRows()
    {
        var history = CreateHistorySource(new List<Model_ReceivingLoad>());
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads(),
            mysqlService: history.Object
        );
        viewModel.CurrentPage.Should().Be(1);
        viewModel.TotalPages.Should().Be(2);

        await viewModel.LoadFromHistoryCommand.ExecuteAsync(null);

        viewModel.ShowEmptyState.Should().BeTrue();
        viewModel.EmptyStateMessage.Should().NotBeNullOrWhiteSpace();
        viewModel.ResultSummary.Should().Be("0 records");
        viewModel.CurrentPage.Should().Be(1);
        viewModel.TotalPages.Should().Be(1);
        viewModel.Loads.Should().BeEmpty();
        viewModel.SaveCommand.CanExecute(null).Should().BeFalse();
        viewModel.NextPageCommand.CanExecute(null).Should().BeFalse();
        viewModel.PreviousPageCommand.CanExecute(null).Should().BeFalse();

        viewModel.FilterStartDate = DateTimeOffset.Now.AddYears(-5);
        viewModel.FilterEndDate = DateTimeOffset.Now.AddDays(1);
        viewModel.SearchText = "MMC000659";
        viewModel.SearchText = string.Empty;

        viewModel.Loads.Should().BeEmpty();
        viewModel.SelectionSummary.Count.Should().Be(0);
    }

    [Fact]
    public async Task LoadFromCurrentLabelsAsync_ShouldShowTheEmptyStateAndDisableSave_WhenTheSourceHasNoRows()
    {
        var labels = CreateLabelsSource(new List<Model_ReceivingLoad>());
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            TestSupport_EditModeViewModelFactory.FortyLoads(),
            mysqlService: labels.Object
        );
        viewModel.TotalPages.Should().Be(2);

        await viewModel.LoadFromCurrentLabelsCommand.ExecuteAsync(null);

        viewModel.CurrentDataSource.Should().Be(Enum_DataSourceType.CurrentLabels);
        viewModel.ShowEmptyState.Should().BeTrue();
        viewModel.EmptyStateMessage.Should().NotBeNullOrWhiteSpace();
        viewModel.CurrentPage.Should().Be(1);
        viewModel.TotalPages.Should().Be(1);
        viewModel.Loads.Should().BeEmpty();
        viewModel.SaveCommand.CanExecute(null).Should().BeFalse();

        viewModel.SearchText = "MMC000659";
        viewModel.SearchText = string.Empty;

        viewModel.Loads.Should().BeEmpty();
    }

    [Fact]
    public async Task LoadFromHistoryAsync_ShouldShowOnlyTheHistoryRowsAndLeaveTheDraftUntouched_WhenTheSameRangeIsReadTwice()
    {
        var sessionLoads = ThreeSessionLoads();
        var historyRows = TestSupport_EditModeViewModelFactory.CreateHistoryRows(3);
        var history = CreateHistorySource(historyRows);
        var workflow = new Mock<IService_ReceivingWorkflow>();

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            sessionLoads,
            mysqlService: history.Object,
            workflow: workflow
        );

        var draft = workflow.Object.CurrentSession.Loads;
        var draftBefore = draft.ToList();
        var rangeStart = new DateTimeOffset(DateTime.Today.AddDays(-14));
        var rangeEnd = new DateTimeOffset(DateTime.Today);
        viewModel.FilterStartDate = rangeStart;
        viewModel.FilterEndDate = rangeEnd;

        await viewModel.LoadFromHistoryCommand.ExecuteAsync(null);
        await viewModel.LoadFromHistoryCommand.ExecuteAsync(null);

        history.Verify(
            service => service.GetAllReceivingLoadsAsync(rangeStart.Date, rangeEnd.Date),
            Times.Exactly(2)
        );
        viewModel.CurrentDataSource.Should().Be(Enum_DataSourceType.History);
        viewModel.Loads.Should().Equal(historyRows);
        viewModel.Loads.Should().NotContain(sessionLoads[0]);
        draft.Should().Equal(draftBefore);
        draft.Should().NotContain(load => load.HistoryRecordID.HasValue);
    }

    private static List<Model_ReceivingLoad> ThreeSessionLoads()
    {
        return
        [
            TestSupport_EditModeViewModelFactory.CreatePersistedRow(
                loadNumber: 1,
                loadId: Guid.NewGuid(),
                weightQuantity: 1000m
            ),
            TestSupport_EditModeViewModelFactory.CreatePersistedRow(
                loadNumber: 2,
                loadId: Guid.NewGuid(),
                weightQuantity: 2000m
            ),
            TestSupport_EditModeViewModelFactory.CreatePersistedRow(
                loadNumber: 3,
                loadId: Guid.NewGuid(),
                weightQuantity: 3000m
            ),
        ];
    }

    private static Mock<IService_MySQL_Receiving> CreateLabelsSource(
        List<Model_ReceivingLoad> rows
    )
    {
        var service = new Mock<IService_MySQL_Receiving>();
        service
            .Setup(mysql => mysql.GetCurrentLabelDataAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(rows));
        return service;
    }

    private static Mock<IService_MySQL_Receiving> CreateHistorySource(
        List<Model_ReceivingLoad> rows
    )
    {
        var service = new Mock<IService_MySQL_Receiving>();
        service
            .Setup(mysql =>
                mysql.GetAllReceivingLoadsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(rows));
        return service;
    }
}
