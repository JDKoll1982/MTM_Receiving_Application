using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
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
using Module_SaveResult = MTM_Receiving_Application.Module_Receiving.Models.Model_SaveResult;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// The finish page prints this receipt's labels and nothing else, and printing never clears a queue row
/// or marks one as printed. The shared queue holds other operators' tags, so a print action that widened
/// its scope would send someone else's labels (FR-067, FR-068).
/// </summary>
public sealed class ViewModel_Receiving_PrintScopeTests
{
    [Fact]
    public async Task PrintReceiptLabelsAsync_ShouldSendOnlyThisReceiptsLabels_WhenTheSaveQueuedThem()
    {
        var loads = new List<Model_ReceivingLoad> { Load("TEST-LOAD-1"), Load("TEST-LOAD-2") };
        var printed = new List<IReadOnlyList<Model_ReceivingLabelContent>>();

        var viewModel = Create(loads, printed);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        printed.Should().ContainSingle();
        printed[0].Should().HaveCount(2, "only the two loads this receipt saved are printed");
    }

    [Fact]
    public async Task PrintReceiptLabelsAsync_ShouldNameThisReceiptWithItsCount_WhenTheSaveQueuedThem()
    {
        var viewModel = Create((Model_ReceivingLoad[])[Load("TEST-LOAD-1")], []);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        viewModel.PrintControl.ScopeName.Should().Be("This receipt");
        viewModel.PrintControl.ScopeCount.Should().Be(1);
        viewModel.ReceiptScopeText.Should().Be("This receipt (1)");
        viewModel.HasReceiptScopeText.Should().BeTrue();
    }

    [Fact]
    public async Task PrintReceiptLabelsAsync_ShouldNotClearTheQueue_WhenTheLabelsArePrinted()
    {
        // FR-068: printing leaves the queue exactly as it was, so a printed tag is still queued until
        // something else removes it and never silently disappears from another operator's list.
        var workflow = CreateWorkflow((Model_ReceivingLoad[])[Load("TEST-LOAD-1")]);

        var viewModel = Create(workflow, []);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        workflow.Verify(
            service =>
                service.SaveSessionAsync(It.IsAny<IProgress<string>>(), It.IsAny<IProgress<int>>()),
            Times.Once
        );
        workflow.Verify(
            service => service.ResetWorkflowAsync(),
            Times.Never,
            "printing must not reset the workflow, the receipt or the queue"
        );
        workflow.Verify(
            service => service.ResetLabelDataAsync(It.IsAny<bool>()),
            Times.Never,
            "printing must not clear or re-mark the queued label rows"
        );
    }

    private static ViewModel_Receiving_Workflow Create(
        IReadOnlyList<Model_ReceivingLoad> loads,
        List<IReadOnlyList<Model_ReceivingLabelContent>> printed
    ) => Create(CreateWorkflow(loads), printed);

    private static ViewModel_Receiving_Workflow Create(
        Mock<IService_ReceivingWorkflow> workflow,
        List<IReadOnlyList<Model_ReceivingLabelContent>> printed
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

        var registry = new Mock<IService_ViewModelRegistry>();
        registry
            .Setup(service => service.GetViewModels<ViewModel_Receiving_EditMode>())
            .Returns(Array.Empty<ViewModel_Receiving_EditMode>());

        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewReceivingLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_ReceivingLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (
                    IReadOnlyList<Model_ReceivingLabelContent> tags,
                    IntPtr _owner,
                    CancellationToken _token,
                    IProgress<Model_SharedProgressStatus>? _progress,
                    Action? _shown
                ) =>
                {
                    printed.Add(tags);
                    return Task.FromResult(
                        new Model_PrintJobResult
                        {
                            JobId = "job-test",
                            Outcome = Enum_PrintJobOutcome.Sent,
                            PageCount = tags.Count,
                        }
                    );
                }
            );

        return new ViewModel_Receiving_Workflow(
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
    }

    private static Mock<IService_ReceivingWorkflow> CreateWorkflow(
        IReadOnlyList<Model_ReceivingLoad> loads
    )
    {
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.POEntry);
        workflow.Setup(service => service.StartWorkflowAsync()).ReturnsAsync(true);
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);
        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(new Model_ReceivingSession { Loads = loads.ToList() });
        workflow
            .Setup(service =>
                service.SaveSessionAsync(It.IsAny<IProgress<string>>(), It.IsAny<IProgress<int>>())
            )
            .ReturnsAsync(
                new Module_SaveResult
                {
                    Success = true,
                    DatabaseSuccess = true,
                    LabelQueueSuccess = true,
                }
            );

        return workflow;
    }

    private static Model_ReceivingLoad Load(string loadId) =>
        new()
        {
            LoadID = Guid.NewGuid(),
            InitialLocation = "TEST-LOC-1",
            HeatLotNumber = loadId,
            WeightQuantity = 100m,
            PartID = "TEST-PART-1",
            PoNumber = "TEST-PO-1",
            IsSelected = true,
        };
}
