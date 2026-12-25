using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// A failed, cancelled or thrown save returns the workflow to the working step with the draft kept and
/// a safe message; the save guard refuses a second save and releases on every outcome; an uncertain
/// outcome reconciles with the stored receipts before a retry submits again (FR-016, FR-017, FR-018).
/// </summary>
public sealed class ViewModel_Receiving_WorkflowSaveRecoveryTests
{
    private const string ValidationAction =
        "The receipt was not saved. Correct the highlighted details and select Save again.";
    private const string CancelledAction =
        "The save was cancelled before the receipt was written. Select Save again when ready.";
    private const string UnexpectedAction = "The save did not complete. Select Retry.";
    private const string ReconcileAction = "Could not check the stored receipts. Select Retry.";

    [Fact]
    public async Task StepChanged_ShouldReturnToTheOriginStepWithTheDraftIntact_WhenTheSaveFailsValidation()
    {
        var harness = await CreateHarnessAsync();
        harness.StubSaveResult(CreateFailure(ValidationAction, "VALID001", "Load 1: invalid weight."));

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(() => harness.ErrorMessages.Count == 1);

        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Review);
        harness.ViewModel.IsReviewVisible.Should().BeTrue();
        harness.ViewModel.IsCompleteVisible.Should().BeFalse();
        harness.ViewModel.CanPrintLabels.Should().BeFalse();
        harness.ViewModel.LastSaveResult.Should().NotBeNull();
        harness.ViewModel.LastSaveResult!.Success.Should().BeFalse();
        harness.ViewModel.LastSaveResult.ReceiptSaveResult!.Failure!.CanRetry.Should().BeTrue();
        harness.Session.Loads.Should().ContainSingle();
        harness.ViewModel.HasPendingDraftWork.Should().BeTrue();
        harness.ViewModel.IsSaveInProgress.Should().BeFalse();
        harness
            .Workflow.Verify(service => service.AdvanceToNextStepAsync(), Times.Never);

        var message = harness.ErrorMessages.Should().ContainSingle().Subject;
        message.Should().Contain("Reference VALID001");
        message.Should().Contain("select Save again");
        message.Should().NotContain("invalid weight");

        // The retry the message offers works: with the input corrected the same rows save and complete.
        harness.StubSaveSuccess();
        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(() => harness.ViewModel.IsCompleteVisible);

        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Complete);
        harness.ViewModel.LastSaveResult!.Success.Should().BeTrue();
    }

    [Fact]
    public async Task StepChanged_ShouldReturnToTheOriginStepWithTheDraftIntact_WhenTheSaveIsCancelled()
    {
        var harness = await CreateHarnessAsync();
        harness.StubSaveResult(
            CreateFailure(
                CancelledAction,
                "CANCEL01",
                "Quality hold acknowledgment required before saving to receiving_label_data."
            )
        );

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(() => harness.ErrorMessages.Count == 1);

        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Review);
        harness.ViewModel.IsReviewVisible.Should().BeTrue();
        harness.ViewModel.IsCompleteVisible.Should().BeFalse();
        harness.ViewModel.LastSaveResult!.Success.Should().BeFalse();
        harness.ViewModel.LastSaveResult.ReceiptSaveResult!.IsUncertain.Should().BeFalse();
        harness.Session.Loads.Should().ContainSingle();
        harness.ViewModel.HasPendingDraftWork.Should().BeTrue();
        harness.ViewModel.IsSaveInProgress.Should().BeFalse();
        harness
            .Workflow.Verify(service => service.AdvanceToNextStepAsync(), Times.Never);

        var message = harness.ErrorMessages.Should().ContainSingle().Subject;
        message.Should().Contain("Reference CANCEL01");
        message.Should().Contain("Select Save again");
        message.Should().NotContain("Quality hold acknowledgment required");
    }

    [Fact]
    public async Task StepChanged_ShouldShowASafeMessageAndKeepTheDraft_WhenTheSaveThrowsBeforeCommit()
    {
        var harness = await CreateHarnessAsync();
        harness.StubSaveThrows(new InvalidOperationException("provider server detail"));

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(() => harness.ErrorMessages.Count == 1);

        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Review);
        harness.ViewModel.IsReviewVisible.Should().BeTrue();
        harness.ViewModel.IsCompleteVisible.Should().BeFalse();
        harness.ViewModel.LastSaveResult!.Success.Should().BeFalse();
        harness.ViewModel.LastSaveResult.ReceiptSaveResult!.IsUncertain.Should().BeTrue();
        harness.Session.Loads.Should().ContainSingle();
        harness.ViewModel.IsSaveInProgress.Should().BeFalse();
        harness
            .Workflow.Verify(service => service.AdvanceToNextStepAsync(), Times.Never);

        var message = harness.ErrorMessages.Should().ContainSingle().Subject;
        message.Should().Contain("Reference ");
        message.Should().Contain("Select Save to retry");
        message.Should().NotContain("provider server detail");
        harness
            .ErrorHandler.Verify(
                handler =>
                    handler.LogErrorAsync(
                        It.IsAny<string>(),
                        It.IsAny<Enum_ErrorSeverity>(),
                        It.IsAny<Exception?>()
                    ),
                Times.Once
            );
    }

    [Fact]
    public async Task StepChanged_ShouldShowTheCompletionScreen_WhenTheSaveConfirmsEveryRow()
    {
        var harness = await CreateHarnessAsync();
        harness.StubSaveSuccess();

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(() => harness.ViewModel.IsCompleteVisible);

        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Complete);
        harness.ViewModel.IsCompleteVisible.Should().BeTrue();
        harness.ViewModel.IsReviewVisible.Should().BeFalse();
        harness.ViewModel.LastSaveResult!.Success.Should().BeTrue();
        harness.ViewModel.CanPrintLabels.Should().BeTrue();
        harness.ViewModel.IsSaveInProgress.Should().BeFalse();
        harness.ErrorMessages.Should().BeEmpty();
        harness.Workflow.Verify(service => service.AdvanceToNextStepAsync(), Times.Once);
    }

    [Fact]
    public async Task StepChanged_ShouldRefuseTheSecondSave_WhenASaveIsAlreadyRunning()
    {
        var harness = await CreateHarnessAsync();
        var gate = new TaskCompletionSource<Model_SaveResult>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        harness.Workflow
            .Setup(service =>
                service.SaveSessionAsync(
                    It.IsAny<IProgress<string>?>(),
                    It.IsAny<IProgress<int>?>()
                )
            )
            .Returns(gate.Task);

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);

        harness.ViewModel.IsSaveInProgress.Should().BeTrue();
        harness.ViewModel.HasPendingDraftWork.Should().BeTrue();

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);

        harness
            .Workflow.Verify(
                service =>
                    service.SaveSessionAsync(
                        It.IsAny<IProgress<string>?>(),
                        It.IsAny<IProgress<int>?>()
                    ),
                Times.Once
            );

        gate.SetResult(CreateSuccess(harness.Load, harness.Session));
        await WaitUntilAsync(() => harness.ViewModel.IsCompleteVisible);

        harness.ViewModel.IsSaveInProgress.Should().BeFalse();
        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Complete);
        harness
            .Workflow.Verify(
                service =>
                    service.SaveSessionAsync(
                        It.IsAny<IProgress<string>?>(),
                        It.IsAny<IProgress<int>?>()
                    ),
                Times.Once
            );
    }

    [Fact]
    public async Task StepChanged_ShouldReleaseTheSaveGuard_WhenTheSaveThrows()
    {
        var harness = await CreateHarnessAsync();
        var saveAttempts = 0;
        harness.Workflow
            .Setup(service =>
                service.SaveSessionAsync(
                    It.IsAny<IProgress<string>?>(),
                    It.IsAny<IProgress<int>?>()
                )
            )
            .Returns(() =>
            {
                saveAttempts++;

                return saveAttempts == 1
                    ? Task.FromException<Model_SaveResult>(
                        new InvalidOperationException("provider server detail")
                    )
                    : Task.FromResult(CreateSuccess(harness.Load, harness.Session));
            });
        harness.StubReconcile(new Model_ReceivingReceiptSaveResult());

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(
            () => harness.ErrorMessages.Count == 1 && !harness.ViewModel.IsSaveInProgress
        );

        harness.ViewModel.IsSaveInProgress.Should().BeFalse();
        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Review);

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(() => harness.ViewModel.IsCompleteVisible);

        saveAttempts.Should().Be(2);
        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Complete);
    }

    [Fact]
    public async Task StepChanged_ShouldReconcileBeforeResubmitting_WhenARetryFollowsAnUncertainOutcome()
    {
        var harness = await CreateHarnessAsync();
        var reconcileCalls = new List<IReadOnlyList<Model_ReceivingLoad>>();
        var saveAttempts = 0;
        harness.Workflow
            .Setup(service =>
                service.SaveSessionAsync(
                    It.IsAny<IProgress<string>?>(),
                    It.IsAny<IProgress<int>?>()
                )
            )
            .Returns(() =>
            {
                saveAttempts++;
                harness.CallOrder.Add($"save:{saveAttempts}");

                return saveAttempts == 1
                    ? Task.FromResult(CreateUncertain("UNCERT01"))
                    : Task.FromResult(CreateSuccess(harness.Load, harness.Session));
            });
        harness.Workflow
            .Setup(service =>
                service.ReconcileReceiptsAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .Returns<IReadOnlyList<Model_ReceivingLoad>>(submitted =>
            {
                harness.CallOrder.Add("reconcile");
                reconcileCalls.Add(submitted);

                return Task.FromResult(new Model_ReceivingReceiptSaveResult());
            });

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(
            () => harness.ErrorMessages.Count == 1 && !harness.ViewModel.IsSaveInProgress
        );

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(() => harness.ViewModel.IsCompleteVisible);

        reconcileCalls.Should().ContainSingle();
        reconcileCalls[0].Select(load => load.LoadID).Should().Equal(harness.Load.LoadID);
        harness.CallOrder.Should().Equal("save:1", "reconcile", "save:2");
        saveAttempts.Should().Be(2);
        harness.ViewModel.LastSaveResult!.Success.Should().BeTrue();
        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Complete);
    }

    [Fact]
    public async Task StepChanged_ShouldCompleteWithoutResubmitting_WhenTheReconciliationFindsTheRowsStored()
    {
        var harness = await CreateHarnessAsync();
        harness.StubSaveResult(CreateUncertain("UNCERT02"));
        harness.StubReconcile(
            new Model_ReceivingReceiptSaveResult
            {
                ReplayedLoadIds = (Guid[])[harness.Load.LoadID],
            }
        );

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(
            () => harness.ErrorMessages.Count == 1 && !harness.ViewModel.IsSaveInProgress
        );

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(() => harness.ViewModel.IsCompleteVisible);

        harness
            .Workflow.Verify(
                service =>
                    service.SaveSessionAsync(
                        It.IsAny<IProgress<string>?>(),
                        It.IsAny<IProgress<int>?>()
                    ),
                Times.Once
            );
        harness
            .Workflow.Verify(
                service =>
                    service.ReconcileReceiptsAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()),
                Times.Once
            );
        harness.ViewModel.LastSaveResult!.Success.Should().BeTrue();
        harness
            .ViewModel.LastSaveResult.ReceiptSaveResult!.ReplayedLoadIds.Should()
            .Contain(harness.Load.LoadID);
        harness.ViewModel.LastSaveResult.LoadsSaved.Should().Be(1);
        harness.ViewModel.IsCompleteVisible.Should().BeTrue();
        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Complete);
    }

    [Fact]
    public async Task StepChanged_ShouldRefuseResubmission_WhenTheReconciliationStaysUncertain()
    {
        var harness = await CreateHarnessAsync();
        harness.StubSaveResult(CreateUncertain("UNCERT03"));
        harness.StubReconcile(
            new Model_ReceivingReceiptSaveResult
            {
                IsUncertain = true,
                Failure = CreateIncident(ReconcileAction, "RECON001"),
            }
        );

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(
            () => harness.ErrorMessages.Count == 1 && !harness.ViewModel.IsSaveInProgress
        );

        harness.ShowStep(Enum_ReceivingWorkflowStep.Saving);
        await WaitUntilAsync(() => harness.ErrorMessages.Count == 2);

        harness.ErrorMessages[1].Should().Contain("Reference RECON001");
        harness.ViewModel.LastSaveResult!.Success.Should().BeFalse();
        harness.ViewModel.IsCompleteVisible.Should().BeFalse();
        harness.Step.Should().Be(Enum_ReceivingWorkflowStep.Review);
        harness.Session.Loads.Should().ContainSingle();
        harness
            .Workflow.Verify(
                service =>
                    service.SaveSessionAsync(
                        It.IsAny<IProgress<string>?>(),
                        It.IsAny<IProgress<int>?>()
                    ),
                Times.Once
            );
    }

    private static async Task<Harness> CreateHarnessAsync()
    {
        var load = new Model_ReceivingLoad
        {
            LoadID = Guid.NewGuid(),
            PartID = "TEST-PART-001",
            PoNumber = "TEST-PO-1",
            PoLineNumber = "1",
            LoadNumber = 1,
            WeightQuantity = 120,
            InitialLocation = "RECV",
        };
        var session = new Model_ReceivingSession();
        session.Loads.Add(load);

        Enum_ReceivingWorkflowStep step = Enum_ReceivingWorkflowStep.Review;
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow.SetupGet(service => service.CurrentStep).Returns(() => step);
        workflow.SetupGet(service => service.CurrentSession).Returns(session);
        workflow.Setup(service => service.StartWorkflowAsync()).ReturnsAsync(true);
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);
        workflow
            .Setup(service => service.GoToStep(It.IsAny<Enum_ReceivingWorkflowStep>()))
            .Returns<Enum_ReceivingWorkflowStep>(target =>
            {
                step = target;
                workflow.Raise(service => service.StepChanged += null, workflow.Object, EventArgs.Empty);
                return Model_ReceivingWorkflowStepResult.SuccessResult(target);
            });
        workflow
            .Setup(service => service.AdvanceToNextStepAsync())
            .Returns(() =>
            {
                if (step == Enum_ReceivingWorkflowStep.Saving)
                {
                    step = Enum_ReceivingWorkflowStep.Complete;
                    workflow.Raise(
                        service => service.StepChanged += null,
                        workflow.Object,
                        EventArgs.Empty
                    );
                }

                return Task.FromResult(Model_ReceivingWorkflowStepResult.SuccessResult(step));
            });

        var errorMessages = new List<string>();
        var errorHandler = new Mock<IService_ErrorHandler>();
        errorHandler
            .Setup(handler =>
                handler.HandleErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<bool>()
                )
            )
            .Callback<string, Enum_ErrorSeverity, Exception?, bool>(
                (message, _, _, _) => errorMessages.Add(message)
            )
            .Returns(Task.CompletedTask);

        var dispatcher = new Mock<IService_Dispatcher>();
        dispatcher
            .Setup(service => service.TryEnqueue(It.IsAny<Action>()))
            .Returns<Action>(callback =>
            {
                callback();
                return true;
            });

        var registry = new Mock<IService_ViewModelRegistry>();
        registry
            .Setup(service => service.GetViewModels<ViewModel_Receiving_EditMode>())
            .Returns(Array.Empty<ViewModel_Receiving_EditMode>());

        var viewModel = new ViewModel_Receiving_Workflow(
            workflow.Object,
            errorHandler.Object,
            new Mock<IService_LoggingUtility>().Object,
            dispatcher.Object,
            new Mock<IService_Window>().Object,
            new Mock<IService_Help>().Object,
            new Mock<IService_LabelViewLauncher>().Object,
            CreateReceivingSettings(),
            new Mock<IService_ReceivingLabelPathResolver>().Object,
            registry.Object,
            new Mock<IService_UserPreferences>().Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_Notification>().Object
        );
        await Task.Delay(25);

        var harness = new Harness(
            workflow,
            errorHandler,
            session,
            load,
            viewModel,
            errorMessages,
            () => step,
            target => step = target
        );
        harness.ShowStep(Enum_ReceivingWorkflowStep.Review);

        return harness;
    }

    private static IService_ReceivingSettings CreateReceivingSettings()
    {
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

        return receivingSettings.Object;
    }

    private static Model_ReceivingIncidentResult CreateIncident(string operatorAction, string code) =>
        new()
        {
            IncidentCode = code,
            OperatorMessage = Helper_Receiving_OperatorMessage.BuildOperatorMessage(
                operatorAction,
                code
            ),
            CanRetry = true,
        };

    private static Model_SaveResult CreateFailure(
        string operatorAction,
        string code,
        string validationError
    ) =>
        new()
        {
            Success = false,
            DatabaseSuccess = false,
            Errors = new List<string> { validationError },
            ReceiptSaveResult = new Model_ReceivingReceiptSaveResult
            {
                Failure = CreateIncident(operatorAction, code),
            },
        };

    private static Model_SaveResult CreateUncertain(string code)
    {
        var failure = CreateIncident(UnexpectedAction, code);

        return new Model_SaveResult
        {
            Success = false,
            DatabaseSuccess = false,
            Errors = new List<string> { failure.OperatorMessage },
            ReceiptSaveResult = new Model_ReceivingReceiptSaveResult
            {
                IsUncertain = true,
                Failure = failure,
            },
        };
    }

    private static Model_SaveResult CreateSuccess(
        Model_ReceivingLoad load,
        Model_ReceivingSession session
    )
    {
        session.Loads.Clear();

        return new Model_SaveResult
        {
            Success = true,
            DatabaseSuccess = true,
            LabelQueueSuccess = true,
            ArchiveQueueSuccess = true,
            LoadsSaved = 1,
            ReceiptSaveResult = new Model_ReceivingReceiptSaveResult
            {
                InsertedLoadIds = (Guid[])[load.LoadID],
            },
        };
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 100 && !condition(); attempt++)
        {
            await Task.Delay(10);
        }
    }

    private sealed class Harness
    {
        private readonly List<string> _errorMessages;
        private readonly Func<Enum_ReceivingWorkflowStep> _getStep;
        private readonly Model_ReceivingLoad _load;
        private readonly Model_ReceivingSession _session;
        private readonly Action<Enum_ReceivingWorkflowStep> _setStep;
        private readonly Mock<IService_ReceivingWorkflow> _workflow;

        public Harness(
            Mock<IService_ReceivingWorkflow> workflow,
            Mock<IService_ErrorHandler> errorHandler,
            Model_ReceivingSession session,
            Model_ReceivingLoad load,
            ViewModel_Receiving_Workflow viewModel,
            List<string> errorMessages,
            Func<Enum_ReceivingWorkflowStep> getStep,
            Action<Enum_ReceivingWorkflowStep> setStep
        )
        {
            _workflow = workflow;
            _session = session;
            _load = load;
            _errorMessages = errorMessages;
            _getStep = getStep;
            _setStep = setStep;

            ErrorHandler = errorHandler;
            ViewModel = viewModel;
        }

        public Mock<IService_ReceivingWorkflow> Workflow => _workflow;

        public Mock<IService_ErrorHandler> ErrorHandler { get; }

        public Model_ReceivingSession Session => _session;

        public Model_ReceivingLoad Load => _load;

        public ViewModel_Receiving_Workflow ViewModel { get; }

        public List<string> ErrorMessages => _errorMessages;

        public List<string> CallOrder { get; } = new();

        public Enum_ReceivingWorkflowStep Step
        {
            get => _getStep();
            set => _setStep(value);
        }

        public void ShowStep(Enum_ReceivingWorkflowStep step)
        {
            Step = step;
            _workflow.Raise(
                service => service.StepChanged += null,
                _workflow.Object,
                EventArgs.Empty
            );
        }

        public void StubSaveResult(Model_SaveResult result) =>
            _workflow
                .Setup(service =>
                    service.SaveSessionAsync(
                        It.IsAny<IProgress<string>?>(),
                        It.IsAny<IProgress<int>?>()
                    )
                )
                .ReturnsAsync(result);

        public void StubSaveSuccess() =>
            _workflow
                .Setup(service =>
                    service.SaveSessionAsync(
                        It.IsAny<IProgress<string>?>(),
                        It.IsAny<IProgress<int>?>()
                    )
                )
                .Returns(() => Task.FromResult(CreateSuccess(Load, Session)));

        public void StubSaveThrows(Exception exception) =>
            _workflow
                .Setup(service =>
                    service.SaveSessionAsync(
                        It.IsAny<IProgress<string>?>(),
                        It.IsAny<IProgress<int>?>()
                    )
                )
                .ThrowsAsync(exception);

        public void StubReconcile(Model_ReceivingReceiptSaveResult result) =>
            _workflow
                .Setup(service =>
                    service.ReconcileReceiptsAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
                )
                .ReturnsAsync(result);
    }
}
