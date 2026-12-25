using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// The workflow's save reports inserted loads and replayed loads separately, and a conflict on a
/// refused replay keeps the operator's draft and never offers that row for printing.
/// </summary>
public sealed class ViewModel_Receiving_WorkflowReceiptSaveTests
{
    [Fact]
    public async Task SaveSession_ShouldKeepTheDraftAndOfferNoPrinting_WhenTheQueueRefusesAConflictingReplay()
    {
        var conflictId = Guid.NewGuid();
        var session = new Model_ReceivingSession
        {
            Loads = new List<Model_ReceivingLoad>
            {
                new() { LoadID = conflictId, PartID = "TEST-CONFLICT-1" },
            },
        };
        var workflow = CreateWorkflowMock();
        workflow.SetupGet(service => service.CurrentSession).Returns(session);
        Enum_ReceivingWorkflowStep currentStep = Enum_ReceivingWorkflowStep.Review;
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);
        workflow
            .Setup(service => service.GoToStep(It.IsAny<Enum_ReceivingWorkflowStep>()))
            .Returns(new Model_ReceivingWorkflowStepResult());

        var saveResult = new Model_SaveResult
        {
            Success = false,
            DatabaseSuccess = false,
            LabelQueueSuccess = false,
            LoadsSaved = 0,
            ReceiptSaveResult = new Model_ReceivingReceiptSaveResult
            {
                ConflictedLoadIds = new List<Guid> { conflictId },
            },
        };
        workflow
            .Setup(service =>
                service.SaveSessionAsync(It.IsAny<IProgress<string>?>(), It.IsAny<IProgress<int>?>())
            )
            .ReturnsAsync(saveResult);

        var labelPrinting = new Mock<IService_LabelPrinting>();
        var viewModel = CreateViewModel(workflow, labelPrinting);
        currentStep = Enum_ReceivingWorkflowStep.Saving;
        RaiseStepChanged(workflow);
        await WaitForSaveAsync(viewModel);

        viewModel.LastSaveResult.Should().NotBeNull();
        viewModel.LastSaveResult!.Success.Should().BeFalse();
        viewModel.LastSaveResult!.ReceiptSaveResult!.HasConflicts.Should().BeTrue();
        viewModel.LastSaveResult!.ReceiptSaveResult!.ConflictedLoadIds.Should().Contain(conflictId);

        session
            .Loads.Should()
            .ContainSingle(load => load.LoadID == conflictId, "the operator draft is kept");
        workflow.Verify(
            service => service.GoToStep(Enum_ReceivingWorkflowStep.Review),
            Times.AtLeastOnce,
            "a refused row returns the operator to the step they came from"
        );

        viewModel.QueueScopeCounts.ThisReceipt.Should().Be(0);
        viewModel.CanPrintLabels.Should().BeFalse();

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        labelPrinting.Verify(
            service =>
                service.PreviewReceivingLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_ReceivingLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never,
            "a conflicted row is never offered for printing"
        );
    }

    [Fact]
    public async Task SaveSession_ShouldReportInsertedAndReplayedLoadIdsSeparately_WhenTheSaveConfirmsBoth()
    {
        var inserted = new Model_ReceivingLoad { PartID = "TEST-INSERTED-1" };
        var replayed = new Model_ReceivingLoad { PartID = "TEST-REPLAYED-1" };
        var session = new Model_ReceivingSession
        {
            Loads = new List<Model_ReceivingLoad> { inserted, replayed },
        };
        var workflow = CreateWorkflowMock();
        workflow.SetupGet(service => service.CurrentSession).Returns(session);
        Enum_ReceivingWorkflowStep currentStep = Enum_ReceivingWorkflowStep.Review;
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);
        workflow
            .Setup(service => service.AdvanceToNextStepAsync())
            .ReturnsAsync(new Model_ReceivingWorkflowStepResult());

        workflow
            .Setup(service =>
                service.SaveSessionAsync(It.IsAny<IProgress<string>?>(), It.IsAny<IProgress<int>?>())
            )
            .ReturnsAsync(
                new Model_SaveResult
                {
                    Success = true,
                    DatabaseSuccess = true,
                    LabelQueueSuccess = true,
                    ArchiveQueueSuccess = true,
                    LoadsSaved = 2,
                    ReceiptSaveResult = new Model_ReceivingReceiptSaveResult
                    {
                        InsertedLoadIds = new List<Guid> { inserted.LoadID },
                        ReplayedLoadIds = new List<Guid> { replayed.LoadID },
                    },
                }
            )
            .Callback(session.Loads.Clear);

        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewReceivingLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_ReceivingLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(SentJob(2));

        var viewModel = CreateViewModel(workflow, labelPrinting);
        currentStep = Enum_ReceivingWorkflowStep.Saving;
        RaiseStepChanged(workflow);
        await WaitForSaveAsync(viewModel);

        var receiptResult = viewModel.LastSaveResult!.ReceiptSaveResult!;
        receiptResult.InsertedLoadIds.Should().BeEquivalentTo(new[] { inserted.LoadID });
        receiptResult.ReplayedLoadIds.Should().BeEquivalentTo(new[] { replayed.LoadID });
        receiptResult.InsertedLoadIds.Should().NotContain(replayed.LoadID);
        receiptResult.ReplayedLoadIds.Should().NotContain(inserted.LoadID);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        labelPrinting.Verify(
            service =>
                service.PreviewReceivingLabelsAsync(
                    It.Is<IReadOnlyList<Model_ReceivingLabelContent>>(tags =>
                        tags.Count == 2
                        && tags.Any(tag => tag.PartId == inserted.PartID)
                        && tags.Any(tag => tag.PartId == replayed.PartID)
                    ),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once,
            "an inserted load and a replayed load are both confirmed stored"
        );
    }

    private static void RaiseStepChanged(Mock<IService_ReceivingWorkflow> workflow) =>
        workflow.Raise(service => service.StepChanged += null, workflow.Object, EventArgs.Empty);

    private static async Task WaitForSaveAsync(ViewModel_Receiving_Workflow viewModel)
    {
        for (var attempt = 0; attempt < 200 && viewModel.IsSaveInProgress; attempt++)
        {
            await Task.Delay(10);
        }

        for (var attempt = 0; attempt < 200 && viewModel.LastSaveResult is null; attempt++)
        {
            await Task.Delay(10);
        }
    }

    private static Mock<IService_ReceivingWorkflow> CreateWorkflowMock()
    {
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.POEntry);
        workflow.Setup(service => service.StartWorkflowAsync()).ReturnsAsync(true);
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);

        return workflow;
    }

    private static ViewModel_Receiving_Workflow CreateViewModel(
        Mock<IService_ReceivingWorkflow> workflow,
        Mock<IService_LabelPrinting> labelPrinting
    )
    {
        var dispatcher = new Mock<IService_Dispatcher>();
        dispatcher
            .Setup(service => service.TryEnqueue(It.IsAny<Action>()))
            .Returns<Action>(callback =>
            {
                callback();
                return true;
            });

        var receivingSettings = new Mock<IService_ReceivingSettings>();
        receivingSettings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);
        receivingSettings
            .Setup(service =>
                service.FormatAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<int?>())
            )
            .ReturnsAsync(string.Empty);
        receivingSettings
            .Setup(service =>
                service.FormatAsync(
                    It.IsAny<string>(),
                    It.IsAny<object?>(),
                    It.IsAny<object?>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(string.Empty);

        var registry = new Mock<IService_ViewModelRegistry>();
        registry
            .Setup(service => service.GetViewModels<ViewModel_Receiving_EditMode>())
            .Returns(Array.Empty<ViewModel_Receiving_EditMode>());

        var viewModel = new ViewModel_Receiving_Workflow(
            workflow.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            dispatcher.Object,
            new Mock<IService_Window>().Object,
            new Mock<IService_Help>().Object,
            new Mock<IService_LabelViewLauncher>().Object,
            receivingSettings.Object,
            new Mock<IService_ReceivingLabelPathResolver>().Object,
            registry.Object,
            new Mock<IService_UserPreferences>().Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_Notification>().Object,
            labelPrinting: labelPrinting.Object
        );

        return viewModel;
    }

    private static Model_PrintJobResult SentJob(int pageCount) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrinterName = "Receiving Printer",
            PageCount = pageCount,
        };
}
