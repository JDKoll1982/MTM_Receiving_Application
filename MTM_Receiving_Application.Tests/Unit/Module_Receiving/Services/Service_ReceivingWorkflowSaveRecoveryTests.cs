using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

/// <summary>
/// A failed, cancelled or thrown save keeps the draft and never advances; the save guard refuses a
/// second save and releases on every outcome; an uncertain outcome reconciles before a retry.
/// </summary>
public sealed class Service_ReceivingWorkflowSaveRecoveryTests
{
    [Fact]
    public async Task SaveSessionAsync_ShouldRefuseTheSecondSave_WhenASaveIsAlreadyRunning()
    {
        var gate = new TaskCompletionSource<Model_ReceivingReceiptSaveResult>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        var service = CreateService(
            out var mySqlReceivingMock,
            out _,
            out _,
            out var load
        );
        mySqlReceivingMock
            .Setup(receiving =>
                receiving.SaveReceivingLoadsAsync(It.IsAny<List<Model_ReceivingLoad>>())
            )
            .Returns(gate.Task);

        var firstSave = service.SaveSessionAsync();
        var secondSave = await service.SaveSessionAsync();

        service.IsSaving.Should().BeTrue();
        secondSave.Success.Should().BeFalse();
        secondSave.Errors.Should().ContainSingle();
        secondSave.ReceiptSaveResult!.Failure!.OperatorMessage.Should().Contain("already running");

        gate.SetResult(
            new Model_ReceivingReceiptSaveResult
            {
                InsertedLoadIds = new List<Guid> { load.LoadID },
            }
        );
        var firstResult = await firstSave;

        firstResult.Success.Should().BeTrue();
        service.IsSaving.Should().BeFalse();
    }

    [Fact]
    public async Task SaveSessionAsync_ShouldKeepTheDraftAndReportASafeFailure_WhenTheQueueSaveThrows()
    {
        var service = CreateService(
            out var mySqlReceivingMock,
            out _,
            out _,
            out _
        );
        mySqlReceivingMock
            .Setup(receiving =>
                receiving.SaveReceivingLoadsAsync(It.IsAny<List<Model_ReceivingLoad>>())
            )
            .ThrowsAsync(new InvalidOperationException("provider server detail"));

        var result = await service.SaveSessionAsync();

        result.Success.Should().BeFalse();
        service.IsSaving.Should().BeFalse();
        service.CurrentSession.Loads.Should().HaveCount(1);
        result.LoadsSaved.Should().Be(0);
        result.ReceiptSaveResult.Should().NotBeNull();
        result.ReceiptSaveResult!.IsUncertain.Should().BeTrue();
        result.ReceiptSaveResult.Failure.Should().NotBeNull();
        result.Errors.Should().NotContain(error => error.Contains("provider server detail"));
    }

    [Fact]
    public async Task SaveSessionAsync_ShouldCountOnlyConfirmedRows_WhenTheQueueReportsAConflict()
    {
        var service = CreateService(
            out var mySqlReceivingMock,
            out _,
            out _,
            out var load
        );
        mySqlReceivingMock
            .Setup(receiving =>
                receiving.SaveReceivingLoadsAsync(It.IsAny<List<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(
                new Model_ReceivingReceiptSaveResult
                {
                    ConflictedLoadIds = new List<Guid> { load.LoadID },
                }
            );

        var result = await service.SaveSessionAsync();

        result.Success.Should().BeFalse();
        result.LoadsSaved.Should().Be(0);
        result.ReceiptSaveResult!.HasConflicts.Should().BeTrue();
        service.CurrentSession.Loads.Should().HaveCount(1);
    }

    [Fact]
    public async Task AdvanceToNextStepAsync_ShouldRefuseCompletion_WhenTheSaveDidNotSucceed()
    {
        var service = CreateService(
            out _,
            out var validationMock,
            out _,
            out _
        );
        validationMock
            .Setup(validation =>
                validation.ValidateSessionAsync(It.IsAny<List<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(Model_ReceivingValidationResult.Error("Load 1: invalid weight."));
        service.GoToStep(Enum_ReceivingWorkflowStep.Review);
        await service.AdvanceToNextStepAsync();

        await service.SaveSessionAsync();
        var advance = await service.AdvanceToNextStepAsync();

        advance.Success.Should().BeFalse();
        service.CurrentStep.Should().Be(Enum_ReceivingWorkflowStep.Saving);
    }

    [Fact]
    public async Task AdvanceToNextStepAsync_ShouldReachCompletion_WhenTheSaveConfirmedEveryRow()
    {
        var service = CreateService(
            out var mySqlReceivingMock,
            out _,
            out _,
            out var load
        );
        mySqlReceivingMock
            .Setup(receiving =>
                receiving.SaveReceivingLoadsAsync(It.IsAny<List<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(
                new Model_ReceivingReceiptSaveResult
                {
                    InsertedLoadIds = new List<Guid> { load.LoadID },
                }
            );
        service.GoToStep(Enum_ReceivingWorkflowStep.Review);
        await service.AdvanceToNextStepAsync();

        var save = await service.SaveSessionAsync();
        var advance = await service.AdvanceToNextStepAsync();

        save.Success.Should().BeTrue();
        save.LoadsSaved.Should().Be(1);
        advance.Success.Should().BeTrue();
        service.CurrentStep.Should().Be(Enum_ReceivingWorkflowStep.Complete);
    }

    [Fact]
    public async Task ReconcileReceiptsAsync_ShouldReturnTheStoredClassification_WhenTheQueueReportsReplaysAndConflicts()
    {
        var service = CreateService(
            out var mySqlReceivingMock,
            out _,
            out _,
            out var load
        );
        var replayedId = Guid.NewGuid();
        var conflictedId = Guid.NewGuid();
        mySqlReceivingMock
            .Setup(receiving =>
                receiving.ReconcileReceiptsAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(
                new Model_ReceivingReceiptSaveResult
                {
                    ReplayedLoadIds = new List<Guid> { replayedId },
                    ConflictedLoadIds = new List<Guid> { conflictedId },
                }
            );

        var reconciled = await service.ReconcileReceiptsAsync((Model_ReceivingLoad[])[load]);

        reconciled.ReplayedLoadIds.Should().Equal(replayedId);
        reconciled.ConflictedLoadIds.Should().Equal(conflictedId);
        reconciled.IsUncertain.Should().BeFalse();
        mySqlReceivingMock.Verify(
            receiving =>
                receiving.ReconcileReceiptsAsync(
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(loads =>
                        loads.Count == 1 && loads[0].LoadID == load.LoadID
                    )
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task ReconcileReceiptsAsync_ShouldBeUncertain_WhenTheQueuedReadThrows()
    {
        var service = CreateService(
            out var mySqlReceivingMock,
            out _,
            out _,
            out var load
        );
        mySqlReceivingMock
            .Setup(receiving =>
                receiving.ReconcileReceiptsAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .ThrowsAsync(new InvalidOperationException("provider server detail"));

        var reconciled = await service.ReconcileReceiptsAsync((Model_ReceivingLoad[])[load]);

        reconciled.IsUncertain.Should().BeTrue();
        reconciled.Failure.Should().NotBeNull();
        reconciled.Failure!.OperatorMessage.Should().NotContain("provider server detail");
    }

    private static Service_ReceivingWorkflow CreateService(
        out Mock<IService_MySQL_Receiving> mySqlReceivingMock,
        out Mock<IService_ReceivingValidation> validationMock,
        out Mock<IService_SessionManager> sessionManagerMock,
        out Model_ReceivingLoad load
    )
    {
        mySqlReceivingMock = new Mock<IService_MySQL_Receiving>();
        validationMock = new Mock<IService_ReceivingValidation>();
        sessionManagerMock = new Mock<IService_SessionManager>();

        validationMock
            .Setup(validation =>
                validation.ValidateSessionAsync(It.IsAny<List<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(Model_ReceivingValidationResult.Success());
        sessionManagerMock.Setup(manager => manager.SessionExists()).Returns(false);
        sessionManagerMock.Setup(manager => manager.ClearSessionAsync()).ReturnsAsync(true);

        var receivingSettingsMock = new Mock<IService_ReceivingSettings>();
        receivingSettingsMock
            .Setup(settings => settings.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);

        var appSettingsMock = new Mock<IService_AppSettings>();
        appSettingsMock.Setup(settings => settings.GetUseInforVisualMockData()).Returns(false);

        var service = new Service_ReceivingWorkflow(
            sessionManagerMock.Object,
            new Mock<IService_ReceivingLabelData>().Object,
            mySqlReceivingMock.Object,
            validationMock.Object,
            new Mock<IService_QualityHoldWarning>().Object,
            receivingSettingsMock.Object,
            appSettingsMock.Object,
            new Mock<IService_InforVisualMockDataCatalog>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_ViewModelRegistry>().Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_UserPrivileges>().Object,
            new Mock<IService_UserPreferences>().Object
        );

        load = new Model_ReceivingLoad
        {
            LoadID = Guid.NewGuid(),
            PartID = "MMFQH0001",
            PoNumber = "PO-033349",
            PoLineNumber = "1",
            LoadNumber = 1,
            WeightQuantity = 120,
            InitialLocation = "RECV",
        };
        service.CurrentSession.Loads.Add(load);

        return service;
    }
}
