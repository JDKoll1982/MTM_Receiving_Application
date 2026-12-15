using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

public sealed class ViewModel_Receiving_WorkflowTests
{
    [Fact]
    public async Task Constructor_ShouldLoadClearLabelDataAvailability_WhenLabelDataIsActive()
    {
        var workflow = CreateWorkflowMock();
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(true);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        viewModel.CanClearLabelData.Should().BeTrue();
    }

    [Fact]
    public async Task StepChanged_ShouldRefreshClearLabelDataAvailability_WhenTheStepChanges()
    {
        var workflow = CreateWorkflowMock();
        Enum_ReceivingWorkflowStep currentStep = Enum_ReceivingWorkflowStep.ManualEntry;
        var hasActiveLabelData = true;

        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);
        workflow
            .Setup(service => service.HasActiveLabelDataAsync())
            .ReturnsAsync(() => hasActiveLabelData);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        viewModel.CanClearLabelData.Should().BeTrue();

        hasActiveLabelData = false;
        currentStep = Enum_ReceivingWorkflowStep.POEntry;
        workflow.Raise(service => service.StepChanged += null, workflow.Object, EventArgs.Empty);
        await Task.Delay(25);

        viewModel.CanClearLabelData.Should().BeFalse();
    }

    [Fact]
    public async Task StepChanged_ShouldExposeHeaderContextSubtitle_WhenTheStepBecomesReview()
    {
        var workflow = CreateWorkflowMock();
        Enum_ReceivingWorkflowStep currentStep = Enum_ReceivingWorkflowStep.ManualEntry;

        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        currentStep = Enum_ReceivingWorkflowStep.Review;
        workflow.Raise(service => service.StepChanged += null, workflow.Object, EventArgs.Empty);

        viewModel.CurrentHeaderTitle.Should().Be("Receiving - Review & Save");
        viewModel
            .CurrentHeaderContextSubtitle.Should()
            .Be("Review every generated load before saving labels and database records.");
    }

    [Fact]
    public async Task Deactivate_ShouldIgnoreStepChanges_WhenDeactivated()
    {
        var workflow = CreateWorkflowMock();
        Enum_ReceivingWorkflowStep currentStep = Enum_ReceivingWorkflowStep.ManualEntry;
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        viewModel.Deactivate();
        currentStep = Enum_ReceivingWorkflowStep.Review;
        RaiseStepChanged(workflow);

        viewModel.IsReviewVisible.Should().BeFalse();
        viewModel.CurrentHeaderTitle.Should().Be("Receiving - Manual Entry");
    }

    [Fact]
    public async Task NextStepCommand_ShouldExecuteOnThePoPage_WhenNoPartIsChosenYet()
    {
        // The part is chosen on the page after the PO, so the PO page must be free to move on
        // without one - once its part list has actually been loaded.
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.POEntry);
        workflow.SetupGet(service => service.CurrentPart).Returns((Model_InforVisualPart?)null);
        workflow.SetupGet(service => service.CurrentPONumber).Returns("PO-066868");
        workflow.SetupGet(service => service.IsPoPartListLoaded).Returns(true);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        RaiseStepChanged(workflow);

        viewModel.NextStepCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task NextStepCommand_ShouldNotExecuteOnThePoPage_UntilThePoPartListIsLoaded()
    {
        // A typed-in PO number alone leaves the part page with nothing to choose from, so the walk
        // must not be able to reach it.
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.POEntry);
        workflow.SetupGet(service => service.CurrentPONumber).Returns("PO-066868");
        workflow.SetupGet(service => service.IsPoPartListLoaded).Returns(false);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        RaiseStepChanged(workflow);

        viewModel.NextStepCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task NextStepCommand_ShouldNotExecute_WhenThePartStepHasNoSelectedPart()
    {
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.PartSelection);
        workflow.SetupGet(service => service.CurrentPart).Returns((Model_InforVisualPart?)null);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        RaiseStepChanged(workflow);

        viewModel.NextStepCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task NextStepCommand_ShouldExecute_WhenThePartStepHasASelectedPart()
    {
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.PartSelection);
        workflow
            .SetupGet(service => service.CurrentPart)
            .Returns(new Model_InforVisualPart { PartID = "TEST-PART" });

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        RaiseStepChanged(workflow);

        viewModel.NextStepCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task PreviousStepCommand_ShouldNotExecute_OnTheCompleteStep()
    {
        var workflow = CreateWorkflowMock();

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        RaiseStepChanged(workflow);

        viewModel.PreviousStepCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task NavigationCommands_ShouldExecute_WhenBothButtonsAreOffered()
    {
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.LoadEntry);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        RaiseStepChanged(workflow);

        viewModel.PreviousStepCommand.CanExecute(null).Should().BeTrue();
        viewModel.NextStepCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task HeaderStepBar_ShouldListTheWalkAndPointAtThePartStep_WhenThePartStepIsOpen()
    {
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.PartSelection);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        RaiseStepChanged(workflow);

        viewModel.IsHeaderStepBarVisible.Should().BeTrue();
        viewModel
            .HeaderStepBarSteps.Should()
            .Equal("Enter PO", "Part", "Loads", "Weight/Qty", "Heat/Lot", "Package", "Review");
        viewModel
            .HeaderStepBarIndex.Should()
            .Be(1, "the header bar is zero-based and Part is the second step");
    }

    [Fact]
    public async Task HeaderStepBar_ShouldHideItself_WhenTheModeIsNotAWalk()
    {
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.ManualEntry);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        RaiseStepChanged(workflow);

        viewModel
            .IsHeaderStepBarVisible.Should()
            .BeFalse("manual entry is not part of the guided walk");
        viewModel
            .HeaderStepBarIndex.Should()
            .Be(-1);
    }

    [Fact]
    public void HasReceiverQuantityMismatch_ShouldReportTheTotals_WhenTheLoadsDifferFromTheReceiver()
    {
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.SelectedReceiver)
            .Returns(
                new Model_InforVisualReceiverRow { ReceiverNumber = "TEST-RCV-001", QtyReceived = 120m }
            );
        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_ReceivingSession
                {
                    Loads = new List<Model_ReceivingLoad>
                    {
                        new() { WeightQuantity = 50m },
                        new() { WeightQuantity = 60m },
                    },
                }
            );

        var viewModel = CreateViewModel(workflow);

        var differs = viewModel.HasReceiverQuantityMismatch(
            out var currentTotal,
            out var receiverQty
        );

        differs.Should().BeTrue("110 does not match the 120 the receiver recorded");
        currentTotal.Should().Be(110m);
        receiverQty.Should().Be(120m);
    }

    [Fact]
    public void HasReceiverQuantityMismatch_ShouldBeFalse_WhenTheLoadsMatchTheReceiver()
    {
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.SelectedReceiver)
            .Returns(new Model_InforVisualReceiverRow { QtyReceived = 110.5m });
        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_ReceivingSession
                {
                    Loads = new List<Model_ReceivingLoad>
                    {
                        new() { WeightQuantity = 100m },
                        new() { WeightQuantity = 10.5m },
                    },
                }
            );

        var viewModel = CreateViewModel(workflow);

        viewModel.HasReceiverQuantityMismatch(out _, out _).Should().BeFalse();
    }

    [Fact]
    public void HasReceiverQuantityMismatch_ShouldBeFalse_WhenTheWalkDidNotStartFromAReceiver()
    {
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_ReceivingSession
                {
                    Loads = new List<Model_ReceivingLoad> { new() { WeightQuantity = 10m } },
                }
            );

        var viewModel = CreateViewModel(workflow);

        viewModel
            .HasReceiverQuantityMismatch(out _, out _)
            .Should()
            .BeFalse("a guided walk has no receiver quantity to compare against");
    }

    [Fact]
    public async Task PrintLabelsAsync_ShouldOpenTheResolvedLabel_WhenTheReceivingLabelFileExists()
    {
        const string labelPath = @"C:\labels\TEST-receiving.lbl";
        var launcher = new Mock<IService_LabelViewLauncher>();
        launcher
            .Setup(service => service.ResolveExecutablePathAsync())
            .ReturnsAsync(@"C:\LabelView\LabelView.exe");
        launcher.Setup(service => service.IsLabelFilePathValid(labelPath)).Returns(true);
        launcher
            .Setup(service => service.LaunchOrFocusLabelAsync(labelPath))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var labelPathResolver = new Mock<IService_ReceivingLabelPathResolver>();
        labelPathResolver.Setup(service => service.ResolveAsync()).ReturnsAsync(labelPath);

        var viewModel = CreateViewModel(
            CreateWorkflowMock(),
            labelViewLauncher: launcher,
            labelPathResolver: labelPathResolver
        );

        await viewModel.PrintLabelsCommand.ExecuteAsync(null);

        launcher.Verify(service => service.LaunchOrFocusLabelAsync(labelPath), Times.Once);
    }

    [Fact]
    public async Task PrintLabelsAsync_ShouldOpenLabelViewSettings_WhenNoReceivingLabelPathResolves()
    {
        var launcher = new Mock<IService_LabelViewLauncher>();
        launcher
            .Setup(service => service.ResolveExecutablePathAsync())
            .ReturnsAsync(@"C:\LabelView\LabelView.exe");

        var labelPathResolver = new Mock<IService_ReceivingLabelPathResolver>();
        labelPathResolver.Setup(service => service.ResolveAsync()).ReturnsAsync(string.Empty);

        var windowService = new Mock<IService_Window>();
        windowService
            .Setup(service => service.NavigateToSettingsPageAsync(It.IsAny<Type>()))
            .ReturnsAsync(true);

        var viewModel = CreateViewModel(
            CreateWorkflowMock(),
            labelViewLauncher: launcher,
            labelPathResolver: labelPathResolver,
            windowService: windowService
        );

        await viewModel.PrintLabelsCommand.ExecuteAsync(null);

        windowService.Verify(
            service => service.NavigateToSettingsPageAsync(It.IsAny<Type>()),
            Times.Once
        );
        launcher.Verify(service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CanPrintLabels_ShouldBeTrue_WhenTheFinishPageQueuedLabels()
    {
        var viewModel = CreateViewModel(CreateWorkflowMock());
        await Task.Delay(25);

        viewModel.LastSaveResult = new Model_SaveResult { LabelQueueSuccess = true };
        viewModel.IsCompleteVisible = true;

        viewModel.CanPrintLabels.Should().BeTrue();
    }

    [Fact]
    public async Task CanPrintLabels_ShouldBeFalse_WhenTheLabelQueueFailed()
    {
        var viewModel = CreateViewModel(CreateWorkflowMock());
        await Task.Delay(25);

        viewModel.LastSaveResult = new Model_SaveResult { LabelQueueSuccess = false };
        viewModel.IsCompleteVisible = true;

        viewModel.CanPrintLabels.Should().BeFalse();
    }

    [Fact]
    public async Task PrintReceiptLabels_ShouldPrintTheQueuedTags_WhenTheServiceIsAvailable()
    {
        var workflow = CreateWorkflowMock();
        var session = new Model_ReceivingSession
        {
            Loads = new List<Model_ReceivingLoad> { new() { PartID = "TEST-961614" } },
        };
        workflow.SetupGet(service => service.CurrentSession).Returns(session);

        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewReceivingLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_ReceivingLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(SentJob(1));

        var viewModel = CreateViewModel(workflow, labelPrinting: labelPrinting);
        SaveReceipt(workflow, session);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        labelPrinting.Verify(
            service =>
                service.PreviewReceivingLabelsAsync(
                    It.Is<IReadOnlyList<Model_ReceivingLabelContent>>(tags =>
                        tags.Count == 1 && tags[0].PartId == "TEST-961614"
                    ),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task PrintBlankLabelsAsync_ShouldSendSelectedTypeAndCount_WhenServiceIsAvailable()
    {
        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewBlankLabelsAsync(
                    "Receiving",
                    3,
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<IProgress<Model_SharedProgressStatus>?>(),
                    It.IsAny<Action?>()
                )
            )
            .ReturnsAsync(SentJob(3));

        var viewModel = CreateViewModel(CreateWorkflowMock(), labelPrinting: labelPrinting);

        var result = await viewModel.PrintBlankLabelsAsync("Receiving", 3);

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Sent);
        labelPrinting.Verify(
            service =>
                service.PreviewBlankLabelsAsync(
                    "Receiving",
                    3,
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<IProgress<Model_SharedProgressStatus>?>(),
                    It.IsAny<Action?>()
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task PrintBlankLabelsAsync_ShouldRefuse_WhenCountIsZero()
    {
        var labelPrinting = new Mock<IService_LabelPrinting>();
        var viewModel = CreateViewModel(CreateWorkflowMock(), labelPrinting: labelPrinting);

        var result = await viewModel.PrintBlankLabelsAsync("Receiving", 0);

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Refused);
        result.Message.Should().Contain("at least one blank label");
        labelPrinting.Verify(
            service =>
                service.PreviewBlankLabelsAsync(
                    It.IsAny<string>(),
                    It.IsAny<int>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<IProgress<Model_SharedProgressStatus>?>(),
                    It.IsAny<Action?>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task PrintReceiptLabels_ShouldPrintOnlyTheSavedTags_WhenTheSessionHoldsMoreLoadsAfterTheSave()
    {
        var workflow = CreateWorkflowMock();
        var session = new Model_ReceivingSession
        {
            Loads = new List<Model_ReceivingLoad> { new() { PartID = "TEST-SAVED" } },
        };
        workflow.SetupGet(service => service.CurrentSession).Returns(session);

        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewReceivingLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_ReceivingLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(SentJob(1));

        var viewModel = CreateViewModel(workflow, labelPrinting: labelPrinting);
        SaveReceipt(workflow, session);

        // A load entered afterwards was never part of the receipt that was just saved.
        session.Loads.Add(new Model_ReceivingLoad { PartID = "TEST-NOT-SAVED" });

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        labelPrinting.Verify(
            service =>
                service.PreviewReceivingLabelsAsync(
                    It.Is<IReadOnlyList<Model_ReceivingLabelContent>>(tags =>
                        tags.Count == 1 && tags[0].PartId == "TEST-SAVED"
                    ),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task PrintReceiptLabels_ShouldNotPrint_WhenTheSessionHoldsNoLoads()
    {
        var workflow = CreateWorkflowMock();
        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(new Model_ReceivingSession { Loads = [] });

        var labelPrinting = new Mock<IService_LabelPrinting>();
        var viewModel = CreateViewModel(workflow, labelPrinting: labelPrinting);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        labelPrinting.Verify(
            service =>
                service.PreviewReceivingLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_ReceivingLabelContent>>(),
                    It.IsAny<IntPtr>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task PrintReceiptLabels_ShouldNotPrint_WhenTheSaveQueuedNoLabels()
    {
        var workflow = CreateWorkflowMock();
        var session = new Model_ReceivingSession
        {
            Loads = new List<Model_ReceivingLoad> { new() { PartID = "TEST-961614" } },
        };
        workflow.SetupGet(service => service.CurrentSession).Returns(session);

        var labelPrinting = new Mock<IService_LabelPrinting>();
        var viewModel = CreateViewModel(workflow, labelPrinting: labelPrinting);
        SaveReceipt(workflow, session, success: false);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        labelPrinting.Verify(
            service =>
                service.PreviewReceivingLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_ReceivingLabelContent>>(),
                    It.IsAny<IntPtr>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task PrintReceiptLabels_ShouldReportAFailure_WhenThePrinterRejectsTheJob()
    {
        var workflow = CreateWorkflowMock();
        var session = new Model_ReceivingSession
        {
            Loads = new List<Model_ReceivingLoad> { new() { PartID = "TEST-961614" } },
        };
        workflow.SetupGet(service => service.CurrentSession).Returns(session);

        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewReceivingLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_ReceivingLabelContent>>(),
                    It.IsAny<IntPtr>()
                )
            )
            .ReturnsAsync(FailedJob("No printer is available."));

        var viewModel = CreateViewModel(workflow, labelPrinting: labelPrinting);
        SaveReceipt(workflow, session);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        viewModel.PrintControl.ResultText.Should().Contain("No printer is available.");
    }

    /// <summary>
    /// Runs the workflow's own save the way the step change does, so the finish page holds the labels
    /// that receipt created. The save clears the session exactly as the workflow service does.
    /// </summary>
    private static void SaveReceipt(
        Mock<IService_ReceivingWorkflow> workflow,
        Model_ReceivingSession session,
        bool success = true
    )
    {
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.Saving);
        workflow.Setup(service => service.AdvanceToNextStepAsync()).ReturnsAsync(new Model_ReceivingWorkflowStepResult());
        workflow
            .Setup(service =>
                service.SaveSessionAsync(
                    It.IsAny<IProgress<string>?>(),
                    It.IsAny<IProgress<int>?>()
                )
            )
            .ReturnsAsync(
                new Model_SaveResult
                {
                    Success = success,
                    DatabaseSuccess = success,
                    LabelQueueSuccess = success,
                    LoadsSaved = success ? session.Loads.Count : 0,
                }
            )
            .Callback(() =>
            {
                if (success)
                {
                    session.Loads.Clear();
                }
            });

        RaiseStepChanged(workflow);
    }

    private static void RaiseStepChanged(Mock<IService_ReceivingWorkflow> workflow)
    {
        workflow.Raise(service => service.StepChanged += null, workflow.Object, EventArgs.Empty);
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
        Mock<IService_LabelViewLauncher>? labelViewLauncher = null,
        Mock<IService_ReceivingLabelPathResolver>? labelPathResolver = null,
        Mock<IService_Window>? windowService = null,
        Mock<IService_LabelPrinting>? labelPrinting = null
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

        return new ViewModel_Receiving_Workflow(
            workflow.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            dispatcher.Object,
            (windowService ?? new Mock<IService_Window>()).Object,
            new Mock<IService_Help>().Object,
            (labelViewLauncher ?? new Mock<IService_LabelViewLauncher>()).Object,
            receivingSettings.Object,
            (labelPathResolver ?? new Mock<IService_ReceivingLabelPathResolver>()).Object,
            registry.Object,
            new Mock<IService_UserPreferences>().Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_Notification>().Object,
            labelPrinting: labelPrinting?.Object
        );
    }

    private static Model_PrintJobResult SentJob(int pageCount) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrinterName = "Receiving Printer",
            PageCount = pageCount,
        };

    private static Model_PrintJobResult FailedJob(string message) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Failed,
            PrinterName = "Receiving Printer",
            Message = message,
        };
}
