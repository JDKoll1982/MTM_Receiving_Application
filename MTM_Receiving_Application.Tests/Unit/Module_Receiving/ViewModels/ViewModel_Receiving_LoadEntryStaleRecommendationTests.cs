using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

public sealed class ViewModel_Receiving_LoadEntryStaleRecommendationTests
{
    private const string PoNumber = "PO-066868";
    private const string PartId = "MMC650";

    // ── FR-022: recommendation reads are versioned ──────────────────────────────

    [Fact]
    public async Task RefreshRecommendedLocationsAsync_ShouldClearRecommendedLocations_WhenThePreviousChoicesAreShown()
    {
        var harness = new Harness();
        var pending = new TaskCompletionSource<
            Model_Dao_Result<List<Model_ReceivingRecommendedLocation>>
        >();
        harness
            .ReconciliationService.SetupSequence(service =>
                service.GetRecommendedLocationsAsync(
                    PoNumber,
                    PartId,
                    "1",
                    It.IsAny<DateTime?>()
                )
            )
            .ReturnsAsync(Recommendation("RACK-A1"))
            .Returns(pending.Task);

        await harness.ViewModel.RefreshRecommendedLocationsAsync();
        harness.ViewModel.RecommendedLocations.Should().ContainSingle();

        var read = harness.ViewModel.RefreshRecommendedLocationsAsync();

        harness.ViewModel.IsRecommendedLocationsLoading.Should().BeTrue();
        harness.ViewModel.RecommendedLocations.Should().BeEmpty();
        harness.ViewModel.HasRecommendedLocations.Should().BeFalse();

        pending.SetResult(Recommendation("RACK-B2"));
        await read;

        harness.ViewModel.IsRecommendedLocationsLoading.Should().BeFalse();
        harness
            .ViewModel.RecommendedLocations.Should()
            .ContainSingle(location => location.LocationId == "RACK-B2");
    }

    [Fact]
    public async Task RefreshRecommendedLocationsAsync_ShouldDiscardTheResult_WhenTheStepLeavesDuringTheRead()
    {
        var harness = new Harness();
        var pending = new TaskCompletionSource<
            Model_Dao_Result<List<Model_ReceivingRecommendedLocation>>
        >();
        harness
            .ReconciliationService.Setup(service =>
                service.GetRecommendedLocationsAsync(
                    PoNumber,
                    PartId,
                    "1",
                    It.IsAny<DateTime?>()
                )
            )
            .Returns(pending.Task);

        var read = harness.ViewModel.RefreshRecommendedLocationsAsync();
        harness.ViewModel.IsRecommendedLocationsLoading.Should().BeTrue();

        harness.CurrentStep = Enum_ReceivingWorkflowStep.PartSelection;
        harness.RaiseStepChanged();

        harness
            .ViewModel.IsRecommendedLocationsLoading.Should()
            .BeFalse("loading belongs to the request that the step still owns");

        pending.SetResult(Recommendation("RACK-LATE"));
        await read;

        harness.ViewModel.RecommendedLocations.Should().BeEmpty();
        harness.ViewModel.IsRecommendedLocationsRetryAvailable.Should().BeFalse();
        harness.ViewModel.RecommendedLocationsMessage.Should().NotContain("RACK-LATE");
    }

    [Fact]
    public async Task RefreshRecommendedLocationsAsync_ShouldDiscardTheEarlierResult_WhenANewerReadStartsBeforeItCompletes()
    {
        var harness = new Harness();
        var earlier = new TaskCompletionSource<
            Model_Dao_Result<List<Model_ReceivingRecommendedLocation>>
        >();
        var later = new TaskCompletionSource<
            Model_Dao_Result<List<Model_ReceivingRecommendedLocation>>
        >();
        harness
            .ReconciliationService.SetupSequence(service =>
                service.GetRecommendedLocationsAsync(
                    PoNumber,
                    PartId,
                    "1",
                    It.IsAny<DateTime?>()
                )
            )
            .Returns(earlier.Task)
            .Returns(later.Task);

        var firstRead = harness.ViewModel.RefreshRecommendedLocationsAsync();
        var secondRead = harness.ViewModel.RefreshRecommendedLocationsAsync();

        later.SetResult(Recommendation("RACK-NEW"));
        await secondRead;
        earlier.SetResult(Recommendation("RACK-OLD"));
        await firstRead;

        harness
            .ViewModel.RecommendedLocations.Should()
            .ContainSingle(location => location.LocationId == "RACK-NEW");
        harness.ViewModel.IsRecommendedLocationsLoading.Should().BeFalse();
    }

    [Fact]
    public async Task RefreshRecommendedLocationsAsync_ShouldKeepLoading_WhenAnEarlierReadFailsAfterANewerReadStarts()
    {
        var harness = new Harness();
        var earlier = new TaskCompletionSource<
            Model_Dao_Result<List<Model_ReceivingRecommendedLocation>>
        >();
        var later = new TaskCompletionSource<
            Model_Dao_Result<List<Model_ReceivingRecommendedLocation>>
        >();
        harness
            .ReconciliationService.SetupSequence(service =>
                service.GetRecommendedLocationsAsync(
                    PoNumber,
                    PartId,
                    "1",
                    It.IsAny<DateTime?>()
                )
            )
            .Returns(earlier.Task)
            .Returns(later.Task);

        var firstRead = harness.ViewModel.RefreshRecommendedLocationsAsync();
        var secondRead = harness.ViewModel.RefreshRecommendedLocationsAsync();

        earlier.SetResult(
            Model_Dao_Result_Factory.Failure<List<Model_ReceivingRecommendedLocation>>(
                "the earlier read failed"
            )
        );
        await firstRead;

        harness
            .ViewModel.IsRecommendedLocationsLoading.Should()
            .BeTrue("the current request is still running");
        harness.ViewModel.IsRecommendedLocationsRetryAvailable.Should().BeFalse();
        harness.ViewModel.RecommendedLocations.Should().BeEmpty();

        later.SetResult(Recommendation("RACK-NEW"));
        await secondRead;

        harness.ViewModel.IsRecommendedLocationsLoading.Should().BeFalse();
        harness
            .ViewModel.RecommendedLocations.Should()
            .ContainSingle(location => location.LocationId == "RACK-NEW");
    }

    [Fact]
    public async Task Deactivate_ShouldDiscardThePendingPartStockResult_WhenThePageUnloadsDuringTheRead()
    {
        var harness = new Harness();
        harness.WorkflowService.Object.CurrentPONumber = string.Empty;
        var pending = new TaskCompletionSource<
            Model_Dao_Result<List<Model_InforVisualMaterialLocationRow>>
        >();
        harness
            .InforVisualService.Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, PartId, "002")
            )
            .Returns(pending.Task);

        var read = harness.ViewModel.RefreshRecommendedLocationsAsync();
        harness.ViewModel.Deactivate();

        pending.SetResult(
            Model_Dao_Result_Factory.Success(
                new List<Model_InforVisualMaterialLocationRow>
                {
                    new()
                    {
                        WarehouseCode = "002",
                        LocationId = "RECV",
                        Quantity = 5m,
                    },
                }
            )
        );
        await read;

        harness.ViewModel.RecommendedLocations.Should().BeEmpty();
        harness.ViewModel.IsRecommendedLocationsLoading.Should().BeFalse();
    }

    // ── FR-023: a failed read shows an inline retry and leaves no unobserved exception ─────────

    [Fact]
    public async Task RefreshRecommendedLocationsAsync_ShouldShowAnInlineRetry_WhenTheRecommendationReadFails()
    {
        var harness = new Harness();
        harness
            .ReconciliationService.Setup(service =>
                service.GetRecommendedLocationsAsync(
                    PoNumber,
                    PartId,
                    "1",
                    It.IsAny<DateTime?>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_ReceivingRecommendedLocation>>(
                    "Infor Visual MTMFG.SERVER procedure sp_GetRecommendedLocations failed"
                )
            );

        await harness.ViewModel.RefreshRecommendedLocationsAsync();

        harness.ViewModel.IsRecommendedLocationsRetryAvailable.Should().BeTrue();
        harness.ViewModel.RecommendedLocations.Should().BeEmpty();
        harness.ViewModel.RecommendedLocationsMessage.Should().Contain("Retry");
        harness.ViewModel.RecommendedLocationsMessage.Should().Contain("Reference ");
        harness.ViewModel.RecommendedLocationsMessage.Should().NotContain("MTMFG");
        harness
            .ViewModel.RecommendedLocationsMessage.Should()
            .NotContain("sp_GetRecommendedLocations");
        harness.ViewModel.IsRecommendedLocationsLoading.Should().BeFalse();
    }

    [Fact]
    public async Task RefreshRecommendedLocationsAsync_ShouldHandleTheException_WhenTheRecommendationReadThrows()
    {
        var harness = new Harness();
        harness
            .ReconciliationService.Setup(service =>
                service.GetRecommendedLocationsAsync(
                    PoNumber,
                    PartId,
                    "1",
                    It.IsAny<DateTime?>()
                )
            )
            .ThrowsAsync(new InvalidOperationException("MTMFG server timeout"));

        Func<Task> act = harness.ViewModel.RefreshRecommendedLocationsAsync;

        await act.Should().NotThrowAsync();
        harness.ViewModel.IsRecommendedLocationsRetryAvailable.Should().BeTrue();
        harness.ViewModel.RecommendedLocationsMessage.Should().Contain("Retry");
        harness.ViewModel.IsRecommendedLocationsLoading.Should().BeFalse();
        harness
            .ErrorHandler.Verify(
                service =>
                    service.LogErrorAsync(
                        It.IsAny<string>(),
                        Enum_ErrorSeverity.Error,
                        It.IsAny<Exception?>()
                    ),
                Times.Once
            );
    }

    [Fact]
    public async Task RefreshRecommendedLocationsAsync_ShouldShowAnInlineRetry_WhenThePartStockReadThrows()
    {
        var harness = new Harness();
        harness.WorkflowService.Object.CurrentPONumber = string.Empty;
        harness
            .InforVisualService.Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, PartId, "002")
            )
            .ThrowsAsync(new InvalidOperationException("MTMFG server timeout"));

        Func<Task> act = harness.ViewModel.RefreshRecommendedLocationsAsync;

        await act.Should().NotThrowAsync();
        harness.ViewModel.IsRecommendedLocationsRetryAvailable.Should().BeTrue();
        harness.ViewModel.RecommendedLocationsMessage.Should().Contain("Retry");
        harness.ViewModel.IsRecommendedLocationsLoading.Should().BeFalse();
    }

    [Fact]
    public async Task RetryRecommendedLocationsCommand_ShouldLoadTheLocations_WhenTheEarlierReadFailed()
    {
        var harness = new Harness();
        harness
            .ReconciliationService.SetupSequence(service =>
                service.GetRecommendedLocationsAsync(
                    PoNumber,
                    PartId,
                    "1",
                    It.IsAny<DateTime?>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_ReceivingRecommendedLocation>>(
                    "the first read failed"
                )
            )
            .ReturnsAsync(Recommendation("RACK-A1"));

        await harness.ViewModel.RefreshRecommendedLocationsAsync();
        harness.ViewModel.IsRecommendedLocationsRetryAvailable.Should().BeTrue();

        await harness.ViewModel.RetryRecommendedLocationsCommand.ExecuteAsync(null);

        harness.ViewModel.IsRecommendedLocationsRetryAvailable.Should().BeFalse();
        harness
            .ViewModel.RecommendedLocations.Should()
            .ContainSingle(location => location.LocationId == "RACK-A1");
    }

    private static Model_Dao_Result<List<Model_ReceivingRecommendedLocation>> Recommendation(
        string locationId
    ) =>
        Model_Dao_Result_Factory.Success(
            new List<Model_ReceivingRecommendedLocation>
            {
                new()
                {
                    WarehouseId = "002",
                    LocationId = locationId,
                    QuantityOnHand = 4m,
                    ReasonText = "current stock for selected part",
                },
            }
        );

    private sealed class Harness
    {
        public Harness()
        {
            WorkflowService = new Mock<IService_ReceivingWorkflow>();
            WorkflowService.SetupProperty(service => service.CurrentLocation, string.Empty);
            WorkflowService.SetupProperty(service => service.NumberOfLoads, 1);
            WorkflowService.SetupProperty(service => service.CurrentPONumber, PoNumber);
            WorkflowService.SetupProperty(
                service => service.CurrentPart,
                new Model_InforVisualPart
                {
                    PartID = PartId,
                    Description = "Mock steel coil",
                    POLineNumber = "1",
                }
            );
            WorkflowService.Setup(service => service.CurrentStep).Returns(() => CurrentStep);
            WorkflowService.Setup(service => service.CurrentReceiverRemainingQty).Returns(0m);
            WorkflowService.Setup(service => service.IsByReceiverFlow).Returns(false);

            var validationService = new Mock<IService_ReceivingValidation>();
            validationService.SetupGet(service => service.UseMockLocationList).Returns(false);
            validationService
                .SetupGet(service => service.PresetLocations)
                .Returns(new List<string>());

            var receivingSettings = new Mock<IService_ReceivingSettings>();
            receivingSettings
                .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
                .ReturnsAsync((string key, int? _) => key);

            ErrorHandler = new Mock<IService_ErrorHandler>();
            ErrorHandler
                .Setup(service =>
                    service.LogErrorAsync(
                        It.IsAny<string>(),
                        It.IsAny<Enum_ErrorSeverity>(),
                        It.IsAny<Exception?>()
                    )
                )
                .Returns(Task.CompletedTask);

            ReconciliationService = new Mock<IService_ReceivingLocationReconciliation>();
            InforVisualService = new Mock<IService_InforVisual>();

            ViewModel = new ViewModel_Receiving_LoadEntry(
                WorkflowService.Object,
                validationService.Object,
                InforVisualService.Object,
                ReconciliationService.Object,
                new Mock<IService_Help>().Object,
                receivingSettings.Object,
                ErrorHandler.Object,
                new Mock<IService_LoggingUtility>().Object,
                new Mock<IService_ViewModelRegistry>().Object,
                new Mock<IService_Notification>().Object
            );
        }

        public Enum_ReceivingWorkflowStep CurrentStep { get; set; } =
            Enum_ReceivingWorkflowStep.LoadEntry;

        public Mock<IService_ReceivingWorkflow> WorkflowService { get; }

        public Mock<IService_ReceivingLocationReconciliation> ReconciliationService { get; }

        public Mock<IService_InforVisual> InforVisualService { get; }

        public Mock<IService_ErrorHandler> ErrorHandler { get; }

        public ViewModel_Receiving_LoadEntry ViewModel { get; }

        public void RaiseStepChanged() =>
            WorkflowService.Raise(
                service => service.StepChanged += null,
                WorkflowService.Object,
                EventArgs.Empty
            );
    }
}
