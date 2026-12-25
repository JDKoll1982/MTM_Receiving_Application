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

public sealed class ViewModel_Receiving_POEntryStaleLookupTests
{
    // ── FR-024: a delayed part lookup is discarded when its context changed ─────

    [Fact]
    public async Task LookupPartCommand_ShouldDiscardTheResult_WhenTheTypedInputChangesDuringTheRead()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        var delayed = new TaskCompletionSource<Model_Dao_Result<Model_InforVisualPart?>>();
        inforVisual.Setup(service => service.GetPartByIDAsync("MMC650")).Returns(delayed.Task);

        var harness = new Harness(inforVisual);
        harness.ViewModel.PartID = "MMC650";

        var lookup = harness.ViewModel.LookupPartCommand.ExecuteAsync(null);
        harness.ViewModel.PartID = "MMC900";
        delayed.SetResult(PartResult("MMC650"));
        await lookup;

        harness.ViewModel.PartID.Should().Be("MMC900");
        harness.ViewModel.SelectedPart.Should().BeNull();
        harness.ViewModel.Parts.Should().BeEmpty();
        harness.WorkflowService.Verify(
            service => service.AdvanceToNextStepAsync(),
            Times.Never
        );
        harness.WorkflowService.Verify(
            service => service.RaiseStatusMessage(It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task LookupPartCommand_ShouldDiscardTheResult_WhenTheFlowModeChangesDuringTheRead()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        var delayed = new TaskCompletionSource<Model_Dao_Result<Model_InforVisualPart?>>();
        inforVisual.Setup(service => service.GetPartByIDAsync("MMC650")).Returns(delayed.Task);

        var harness = new Harness(inforVisual);
        harness.ViewModel.IsNonPOItem = true;
        harness.ViewModel.PartID = "MMC650";

        var lookup = harness.ViewModel.LookupPartCommand.ExecuteAsync(null);
        harness.ViewModel.IsNonPOItem = false;
        delayed.SetResult(PartResult("MMC650"));
        await lookup;

        harness.ViewModel.SelectedPart.Should().BeNull();
        harness.ViewModel.Parts.Should().BeEmpty();
        harness.WorkflowService.Object.CurrentPart.Should().BeNull();
        harness.WorkflowService.Verify(
            service => service.AdvanceToNextStepAsync(),
            Times.Never
        );
    }

    [Fact]
    public async Task LookupPartCommand_ShouldDiscardTheResult_WhenTheStepChangesDuringTheRead()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        var delayed = new TaskCompletionSource<Model_Dao_Result<Model_InforVisualPart?>>();
        inforVisual.Setup(service => service.GetPartByIDAsync("MMC650")).Returns(delayed.Task);

        var harness = new Harness(inforVisual);
        harness.ViewModel.IsNonPOItem = true;
        harness.ViewModel.PartID = "MMC650";

        var lookup = harness.ViewModel.LookupPartCommand.ExecuteAsync(null);
        harness.CurrentStep = Enum_ReceivingWorkflowStep.LoadEntry;
        delayed.SetResult(PartResult("MMC650"));
        await lookup;

        harness.ViewModel.SelectedPart.Should().BeNull();
        harness.ViewModel.Parts.Should().BeEmpty();
        harness.WorkflowService.Object.CurrentPart.Should().BeNull();
        harness.WorkflowService.Verify(
            service => service.AdvanceToNextStepAsync(),
            Times.Never
        );
    }

    [Fact]
    public async Task LookupPartCommand_ShouldDiscardThePickedPart_WhenTheTypedInputChangesWhileTheFuzzyPickerIsOpen()
    {
        var inforVisual = FuzzyNotFoundInforVisual();
        var opened = new TaskCompletionSource();
        var picked = new TaskCompletionSource<Model_FuzzySearchResult?>();
        var harness = new Harness(
            inforVisual,
            fuzzyPicker: (_, _) =>
            {
                opened.TrySetResult();
                return picked.Task;
            }
        );
        harness.ViewModel.IsNonPOItem = true;
        harness.ViewModel.PartID = "MMC";

        var lookup = harness.ViewModel.LookupPartCommand.ExecuteAsync(null);
        await opened.Task;
        harness.ViewModel.PartID = "MMC900";
        picked.SetResult(FuzzyCandidate("MMC650"));
        await lookup;

        inforVisual.Verify(service => service.GetPartByIDAsync("MMC650"), Times.Never);
        harness.ViewModel.PartID.Should().Be("MMC900");
        harness.ViewModel.SelectedPart.Should().BeNull();
        harness.ViewModel.Parts.Should().BeEmpty();
        harness.WorkflowService.Verify(
            service => service.AdvanceToNextStepAsync(),
            Times.Never
        );
    }

    [Fact]
    public async Task LookupPartCommand_ShouldDiscardThePickedPart_WhenTheStepChangesWhileTheFuzzyPickerIsOpen()
    {
        var inforVisual = FuzzyNotFoundInforVisual();
        var opened = new TaskCompletionSource();
        var picked = new TaskCompletionSource<Model_FuzzySearchResult?>();
        var harness = new Harness(
            inforVisual,
            fuzzyPicker: (_, _) =>
            {
                opened.TrySetResult();
                return picked.Task;
            }
        );
        harness.ViewModel.IsNonPOItem = true;
        harness.ViewModel.PartID = "MMC";

        var lookup = harness.ViewModel.LookupPartCommand.ExecuteAsync(null);
        await opened.Task;
        harness.CurrentStep = Enum_ReceivingWorkflowStep.LoadEntry;
        picked.SetResult(FuzzyCandidate("MMC650"));
        await lookup;

        inforVisual.Verify(service => service.GetPartByIDAsync("MMC650"), Times.Never);
        harness.ViewModel.SelectedPart.Should().BeNull();
        harness.ViewModel.Parts.Should().BeEmpty();
        harness.WorkflowService.Verify(
            service => service.AdvanceToNextStepAsync(),
            Times.Never
        );
    }

    [Fact]
    public async Task LookupPartCommand_ShouldDiscardThePickedPart_WhenTheTypedInputChangesDuringItsRead()
    {
        var inforVisual = FuzzyNotFoundInforVisual();
        var delayed = new TaskCompletionSource<Model_Dao_Result<Model_InforVisualPart?>>();
        inforVisual.Setup(service => service.GetPartByIDAsync("MMC650")).Returns(delayed.Task);
        var harness = new Harness(
            inforVisual,
            fuzzyPicker: (_, _) =>
                Task.FromResult<Model_FuzzySearchResult?>(FuzzyCandidate("MMC650"))
        );
        harness.ViewModel.IsNonPOItem = true;
        harness.ViewModel.PartID = "MMC";

        var lookup = harness.ViewModel.LookupPartCommand.ExecuteAsync(null);
        harness.ViewModel.PartID = "MMC900";
        delayed.SetResult(PartResult("MMC650"));
        await lookup;

        harness.ViewModel.PartID.Should().Be("MMC900");
        harness.ViewModel.SelectedPart.Should().BeNull();
        harness.ViewModel.Parts.Should().BeEmpty();
        harness.WorkflowService.Verify(
            service => service.AdvanceToNextStepAsync(),
            Times.Never
        );
    }

    [Fact]
    public async Task LookupPartCommand_ShouldDiscardThePart_WhenTheStepChangesWhileTheQualityDialogIsOpen()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetPartByIDAsync("QH-1"))
            .ReturnsAsync(PartResult("QH-1"));

        var opened = new TaskCompletionSource();
        var acknowledged = new TaskCompletionSource<bool>();
        var qualityHold = new Mock<IService_QualityHoldWarning>();
        qualityHold.Setup(service => service.IsRestrictedPart("QH-1")).Returns(true);
        qualityHold
            .Setup(service => service.CheckAndWarnAsync("QH-1", null))
            .Callback(() => opened.TrySetResult())
            .Returns(acknowledged.Task);

        var harness = new Harness(inforVisual, qualityHoldWarning: qualityHold);
        harness.ViewModel.IsNonPOItem = true;
        harness.ViewModel.PartID = "QH-1";

        var lookup = harness.ViewModel.LookupPartCommand.ExecuteAsync(null);
        await opened.Task;
        harness.CurrentStep = Enum_ReceivingWorkflowStep.LoadEntry;
        acknowledged.SetResult(true);
        await lookup;

        harness.WorkflowService.Verify(
            service => service.AdvanceToNextStepAsync(),
            Times.Never
        );
        harness.ViewModel.SelectedPart.Should().BeNull();
        harness.ViewModel.Parts.Should().BeEmpty();
    }

    [Fact]
    public async Task LookupPartCommand_ShouldApplyThePickedPartAndAdvance_WhenThePickerSelectionIsCurrent()
    {
        var inforVisual = FuzzyNotFoundInforVisual();
        inforVisual
            .Setup(service => service.GetPartByIDAsync("MMC650"))
            .ReturnsAsync(PartResult("MMC650"));
        var harness = new Harness(
            inforVisual,
            fuzzyPicker: (_, _) =>
                Task.FromResult<Model_FuzzySearchResult?>(FuzzyCandidate("MMC650"))
        );
        harness.ViewModel.IsNonPOItem = true;
        harness.ViewModel.PartID = "MMC";

        await harness.ViewModel.LookupPartCommand.ExecuteAsync(null);

        harness.ViewModel.PartID.Should().Be("MMC650");
        harness.ViewModel.SelectedPart.Should().NotBeNull();
        harness.ViewModel.Parts.Should().ContainSingle(part => part.PartID == "MMC650");
        harness.WorkflowService.Verify(
            service => service.AdvanceToNextStepAsync(),
            Times.Once
        );
    }

    private static Mock<IService_InforVisual> FuzzyNotFoundInforVisual()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetPartByIDAsync("MMC"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_InforVisualPart?>("Part not found.")
            );
        inforVisual
            .Setup(service => service.FuzzySearchPartsAsync("MMC"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_FuzzySearchResult> { FuzzyCandidate("MMC650") }
                )
            );
        return inforVisual;
    }

    private static Model_FuzzySearchResult FuzzyCandidate(string partId) =>
        new() { Key = partId, Label = partId };

    private static Model_Dao_Result<Model_InforVisualPart?> PartResult(string partId) =>
        Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
            new Model_InforVisualPart
            {
                PartID = partId,
                Description = $"Description for {partId}",
            }
        );

    private sealed class Harness
    {
        public Harness(
            Mock<IService_InforVisual> inforVisualService,
            Func<
                string,
                IReadOnlyList<Model_FuzzySearchResult>,
                Task<Model_FuzzySearchResult?>
            >? fuzzyPicker = null,
            Mock<IService_QualityHoldWarning>? qualityHoldWarning = null
        )
        {
            InforVisualService = inforVisualService;

            WorkflowService = new Mock<IService_ReceivingWorkflow>();
            WorkflowService.SetupProperty(service => service.CurrentPONumber, string.Empty);
            WorkflowService.SetupProperty(service => service.CurrentLocation, string.Empty);
            WorkflowService.SetupProperty(service => service.CurrentPOVendor, string.Empty);
            WorkflowService.SetupProperty(service => service.CurrentPOStatus, string.Empty);
            WorkflowService.SetupProperty(service => service.CurrentPODueDate, (DateTime?)null);
            WorkflowService.SetupProperty(
                service => service.CurrentPart,
                (Model_InforVisualPart?)null
            );
            WorkflowService.SetupProperty(service => service.IsPoPartListLoaded, false);
            WorkflowService.Setup(service => service.CurrentStep).Returns(() => CurrentStep);
            WorkflowService
                .Setup(service => service.AdvanceToNextStepAsync())
                .ReturnsAsync(
                    Model_ReceivingWorkflowStepResult.SuccessResult(
                        Enum_ReceivingWorkflowStep.LoadEntry,
                        "moved"
                    )
                );

            var receivingSettings = new Mock<IService_ReceivingSettings>();
            receivingSettings
                .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
                .ReturnsAsync((string key, int? _) => key);
            receivingSettings
                .Setup(service =>
                    service.FormatAsync(It.IsAny<string>(), It.IsAny<object?>(), It.IsAny<int?>())
                )
                .ReturnsAsync((string key, object? arg0, int? userId) => key);

            var holdWarning = qualityHoldWarning ?? new Mock<IService_QualityHoldWarning>();
            if (qualityHoldWarning is null)
            {
                holdWarning
                    .Setup(service => service.IsRestrictedPart(It.IsAny<string>()))
                    .Returns(false);
            }

            ViewModel =
                fuzzyPicker is null
                    ? new ViewModel_Receiving_POEntry(
                        inforVisualService.Object,
                        WorkflowService.Object,
                        new Mock<IService_ErrorHandler>().Object,
                        new Mock<IService_LoggingUtility>().Object,
                        new Mock<IService_Help>().Object,
                        holdWarning.Object,
                        new Mock<IService_InforVisualMockDataCatalog>().Object,
                        new Mock<IService_ViewModelRegistry>().Object,
                        new Mock<IService_Window>().Object,
                        new Mock<IService_AppSettings>().Object,
                        receivingSettings.Object,
                        new Mock<IService_Notification>().Object
                    )
                    : new PickingViewModel(
                        inforVisualService.Object,
                        WorkflowService.Object,
                        holdWarning.Object,
                        receivingSettings.Object,
                        fuzzyPicker
                    );
        }

        public Enum_ReceivingWorkflowStep CurrentStep { get; set; } =
            Enum_ReceivingWorkflowStep.POEntry;

        public Mock<IService_InforVisual> InforVisualService { get; }

        public Mock<IService_ReceivingWorkflow> WorkflowService { get; }

        public ViewModel_Receiving_POEntry ViewModel { get; }
    }

    private sealed class PickingViewModel : ViewModel_Receiving_POEntry
    {
        private readonly Func<
            string,
            IReadOnlyList<Model_FuzzySearchResult>,
            Task<Model_FuzzySearchResult?>
        > _fuzzyPicker;

        public PickingViewModel(
            IService_InforVisual inforVisualService,
            IService_ReceivingWorkflow workflowService,
            IService_QualityHoldWarning qualityHoldWarning,
            IService_ReceivingSettings receivingSettings,
            Func<
                string,
                IReadOnlyList<Model_FuzzySearchResult>,
                Task<Model_FuzzySearchResult?>
            > fuzzyPicker
        )
            : base(
                inforVisualService,
                workflowService,
                new Mock<IService_ErrorHandler>().Object,
                new Mock<IService_LoggingUtility>().Object,
                new Mock<IService_Help>().Object,
                qualityHoldWarning,
                new Mock<IService_InforVisualMockDataCatalog>().Object,
                new Mock<IService_ViewModelRegistry>().Object,
                new Mock<IService_Window>().Object,
                new Mock<IService_AppSettings>().Object,
                receivingSettings,
                new Mock<IService_Notification>().Object
            )
        {
            _fuzzyPicker = fuzzyPicker;
        }

        protected override Task<Model_FuzzySearchResult?> ShowPartFuzzyPickerAsync(
            string searchTerm,
            IReadOnlyList<Model_FuzzySearchResult> items
        ) => _fuzzyPicker(searchTerm, items);
    }
}
