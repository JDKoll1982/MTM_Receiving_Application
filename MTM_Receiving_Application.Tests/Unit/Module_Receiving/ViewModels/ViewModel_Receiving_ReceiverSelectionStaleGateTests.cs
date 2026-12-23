using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// FR-027: receiver rows are only selectable while the list is settled on the receiver selection
/// step, and a read that finishes after the operator left the step is rejected.
/// </summary>
public sealed class ViewModel_Receiving_ReceiverSelectionStaleGateTests
{
    [Fact]
    public async Task IsRowSelectable_ShouldBeFalse_WhenTheRefreshIsStillLoading()
    {
        var rows = CreateRows("TEST-RCV-001", "TEST-RCV-002");
        var pending = new TaskCompletionSource<
            Model_Dao_Result<List<Model_InforVisualReceiverRow>>
        >(TaskCreationOptions.RunContinuationsAsynchronously);
        var harness = new Harness();
        harness
            .InforVisual.SetupSequence(service =>
                service.GetRecentReceiversAsync(It.IsAny<int>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(rows))
            .Returns(pending.Task);

        harness.CreateViewModel();
        await WaitUntilAsync(() => harness.ViewModel.IsLoaded);
        var stale = harness.ViewModel.Rows[0];
        harness.ViewModel.IsRowSelectable(stale).Should().BeTrue();

        var refresh = harness.ViewModel.RefreshCommand.ExecuteAsync(null);

        harness.ViewModel.IsLoading.Should().BeTrue();
        harness.ViewModel.CanSelectRows.Should().BeFalse();
        harness.ViewModel.IsRowSelectable(stale).Should().BeFalse();
        harness.ViewModel.SelectRowCommand.Execute(stale);
        harness.Workflow.Object.SelectedReceiver.Should().BeNull();
        VerifyNoStepChange(harness);

        pending.SetResult(Model_Dao_Result_Factory.Success(rows));
        await refresh;

        harness.ViewModel.IsRowSelectable(stale).Should().BeTrue();
    }

    [Fact]
    public async Task IsRowSelectable_ShouldBeFalse_WhenTheRefreshFails()
    {
        var rows = CreateRows("TEST-RCV-001", "TEST-RCV-002");
        var harness = new Harness();
        harness
            .InforVisual.SetupSequence(service =>
                service.GetRecentReceiversAsync(It.IsAny<int>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(rows))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_InforVisualReceiverRow>>(
                    "TEST-FAILURE"
                )
            );

        harness.CreateViewModel();
        await WaitUntilAsync(() => harness.ViewModel.IsLoaded);
        var stale = harness.ViewModel.Rows[0];

        await harness.ViewModel.RefreshCommand.ExecuteAsync(null);

        harness.ViewModel.IsFailed.Should().BeTrue();
        harness.ViewModel.CanSelectRows.Should().BeFalse();
        harness.ViewModel.IsRowSelectable(stale).Should().BeFalse();
        harness.ViewModel.SelectRowCommand.Execute(stale);
        harness.Workflow.Object.SelectedReceiver.Should().BeNull();
        VerifyNoStepChange(harness);
    }

    [Fact]
    public async Task IsRowSelectable_ShouldBeFalse_WhenARowWasAlreadyChosen()
    {
        var rows = CreateRows("TEST-RCV-001", "TEST-RCV-002");
        var harness = await CreateLoadedHarnessAsync(rows);

        harness.ViewModel.Rows.Should().HaveCount(2);
        var chosen = harness.ViewModel.Rows[0];
        var other = harness.ViewModel.Rows[1];
        harness.ViewModel.SelectRowCommand.Execute(chosen);

        harness.ViewModel.IsChosen.Should().BeTrue();
        harness.ViewModel.CanSelectRows.Should().BeFalse();
        harness.ViewModel.IsRowSelectable(other).Should().BeFalse();

        harness.ViewModel.SelectRowCommand.Execute(other);

        harness
            .Workflow.Object.SelectedReceiver.Should()
            .BeSameAs(chosen, "the later click cannot replace or restart the receipt");
        VerifyStepChange(harness, Enum_ReceivingWorkflowStep.LoadEntry);
    }

    [Fact]
    public async Task IsRowSelectable_ShouldBeFalse_WhenTheStepIsNotReceiverSelection()
    {
        var rows = CreateRows("TEST-RCV-001");
        var harness = await CreateLoadedHarnessAsync(rows);
        var stale = harness.ViewModel.Rows[0];

        harness.LeaveTheStep();

        harness.ViewModel.CanSelectRows.Should().BeFalse();
        harness.ViewModel.IsRowSelectable(stale).Should().BeFalse();
        harness.ViewModel.SelectRowCommand.Execute(stale);
        harness.Workflow.Object.SelectedReceiver.Should().BeNull();
        VerifyNoStepChange(harness);
    }

    [Fact]
    public async Task IsRowSelectable_ShouldBeFalse_WhenTheRowWasRemovedFromTheLatestResult()
    {
        var firstRows = CreateRows("TEST-RCV-001", "TEST-RCV-002");
        var removed = firstRows[0];
        var latestRows = CreateRows("TEST-RCV-002");
        var harness = new Harness();
        harness
            .InforVisual.SetupSequence(service =>
                service.GetRecentReceiversAsync(It.IsAny<int>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(firstRows))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(latestRows));

        harness.CreateViewModel();
        await WaitUntilAsync(() => harness.ViewModel.IsLoaded);

        await harness.ViewModel.RefreshCommand.ExecuteAsync(null);

        harness.ViewModel.CanSelectRows.Should().BeTrue();
        harness.ViewModel.Rows.Should().NotContain(removed);
        harness.ViewModel.IsRowSelectable(removed).Should().BeFalse();
        harness
            .ViewModel.IsRowSelectable(latestRows[0])
            .Should()
            .BeTrue("a row from the newest result stays selectable");

        harness.ViewModel.SelectRowCommand.Execute(removed);

        harness.Workflow.Object.SelectedReceiver.Should().BeNull();
        VerifyNoStepChange(harness);
    }

    [Fact]
    public async Task RefreshCommand_ShouldDiscardTheLateResult_WhenTheStepWasLeftDuringTheRead()
    {
        var firstRows = CreateRows("TEST-RCV-001");
        var lateRows = CreateRows("TEST-RCV-099");
        var pending = new TaskCompletionSource<
            Model_Dao_Result<List<Model_InforVisualReceiverRow>>
        >(TaskCreationOptions.RunContinuationsAsynchronously);
        var harness = new Harness();
        harness
            .InforVisual.SetupSequence(service =>
                service.GetRecentReceiversAsync(It.IsAny<int>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(firstRows))
            .Returns(pending.Task);

        harness.CreateViewModel();
        await WaitUntilAsync(() => harness.ViewModel.IsLoaded);

        var refresh = harness.ViewModel.RefreshCommand.ExecuteAsync(null);
        harness.ViewModel.IsLoading.Should().BeTrue();

        harness.LeaveTheStep();
        pending.SetResult(Model_Dao_Result_Factory.Success(lateRows));
        await refresh;

        harness.ViewModel.IsLoading.Should().BeFalse();
        harness.ViewModel.CanSelectRows.Should().BeFalse();
        harness.ViewModel.Rows.Should().Contain(firstRows[0]);
        harness.ViewModel.Rows.Should().NotContain(lateRows[0]);
        harness.ViewModel.IsRowSelectable(lateRows[0]).Should().BeFalse();
        harness.ViewModel.SelectRowCommand.Execute(lateRows[0]);
        harness.Workflow.Object.SelectedReceiver.Should().BeNull();
        VerifyNoStepChange(harness);
    }

    [Fact]
    public async Task Rows_ShouldStayEmpty_WhenTheStepWasLeftDuringTheFirstRead()
    {
        var lateRows = CreateRows("TEST-RCV-001");
        var pending = new TaskCompletionSource<
            Model_Dao_Result<List<Model_InforVisualReceiverRow>>
        >(TaskCreationOptions.RunContinuationsAsynchronously);
        var harness = new Harness();
        harness.InforVisual
            .Setup(service => service.GetRecentReceiversAsync(It.IsAny<int>()))
            .Returns(pending.Task);

        harness.CreateViewModel();
        harness.ViewModel.IsLoading.Should().BeTrue();

        harness.LeaveTheStep();
        pending.SetResult(Model_Dao_Result_Factory.Success(lateRows));
        await WaitUntilAsync(() => !harness.ViewModel.IsLoading);

        harness.ViewModel.Rows.Should().BeEmpty();
        harness.ViewModel.IsLoaded.Should().BeFalse();
        harness.ViewModel.CanSelectRows.Should().BeFalse();
        harness.ViewModel.IsRowSelectable(lateRows[0]).Should().BeFalse();
    }

    private static async Task<Harness> CreateLoadedHarnessAsync(
        List<Model_InforVisualReceiverRow> rows
    )
    {
        var harness = new Harness();
        harness
            .InforVisual.Setup(service =>
                service.GetRecentReceiversAsync(It.IsAny<int>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(rows));

        harness.CreateViewModel();
        await WaitUntilAsync(() => harness.ViewModel.IsLoaded);
        return harness;
    }

    private static void VerifyNoStepChange(Harness harness) =>
        harness
            .Workflow.Verify(
                service => service.GoToStep(It.IsAny<Enum_ReceivingWorkflowStep>()),
                Times.Never
            );

    private static void VerifyStepChange(
        Harness harness,
        Enum_ReceivingWorkflowStep expectedStep
    ) =>
        harness.Workflow.Verify(
            service => service.GoToStep(expectedStep),
            Times.Once
        );

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 200 && !condition(); attempt++)
        {
            await Task.Delay(10);
        }
    }

    private static List<Model_InforVisualReceiverRow> CreateRows(params string[] receiverNumbers) =>
        receiverNumbers
            .Select(number => new Model_InforVisualReceiverRow
            {
                ReceiverNumber = number,
                PONumber = $"TEST-PO-{number}",
                POLineNumber = "1",
                PartNumber = $"TEST-PART-{number}",
                PartDescription = "TEST PART DESCRIPTION",
                UnitOfMeasure = "LB",
                VendorName = "TEST-VENDOR",
                LocationReceivedTo = "T-00",
                QtyReceived = 10m,
                QtyOrdered = 100m,
                QtyRemaining = 90m,
            })
            .ToList();

    private sealed class Harness
    {
        private Enum_ReceivingWorkflowStep _currentStep =
            Enum_ReceivingWorkflowStep.ReceiverSelection;

        public Harness()
        {
            Workflow = new Mock<IService_ReceivingWorkflow>();
            Workflow.SetupProperty(
                service => service.SelectedReceiver,
                (Model_InforVisualReceiverRow?)null
            );
            Workflow.SetupProperty(service => service.CurrentPONumber, (string?)null);
            Workflow.SetupProperty(service => service.CurrentPart, (Model_InforVisualPart?)null);
            Workflow.SetupProperty(service => service.CurrentLocation, string.Empty);
            Workflow.SetupProperty(service => service.CurrentPOVendor, (string?)null);
            Workflow.SetupGet(service => service.CurrentStep).Returns(() => _currentStep);
            Workflow
                .SetupGet(service => service.SelectedReceiverKey)
                .Returns(() => Workflow.Object.SelectedReceiver?.SelectionKey);
        }

        public Mock<IService_ReceivingWorkflow> Workflow { get; }

        public Mock<IService_InforVisual> InforVisual { get; } = new();

        public ViewModel_Receiving_ReceiverSelection ViewModel { get; private set; } = null!;

        public ViewModel_Receiving_ReceiverSelection CreateViewModel()
        {
            var receivingSettings = new Mock<IService_ReceivingSettings>();
            receivingSettings
                .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
                .ReturnsAsync(string.Empty);
            receivingSettings
                .Setup(service => service.GetIntAsync(It.IsAny<string>(), It.IsAny<int?>()))
                .ReturnsAsync(50);

            ViewModel = new ViewModel_Receiving_ReceiverSelection(
                Workflow.Object,
                InforVisual.Object,
                new Service_Pagination(),
                receivingSettings.Object,
                new Mock<IService_ErrorHandler>().Object,
                new Mock<IService_LoggingUtility>().Object,
                new Mock<IService_Notification>().Object
            );

            return ViewModel;
        }

        public void LeaveTheStep()
        {
            _currentStep = Enum_ReceivingWorkflowStep.LoadEntry;
            Workflow.Raise(service => service.StepChanged += null, EventArgs.Empty);
        }
    }
}
