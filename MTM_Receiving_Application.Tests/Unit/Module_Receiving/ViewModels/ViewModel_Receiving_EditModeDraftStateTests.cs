using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers the shared draft state both navigation checks consult (FR-029): editor snapshot
/// differences and staged deletions including filtered-out rows, the workflow draft, a running
/// save blocking the move, a clean view leaving without a prompt, and a refused move keeping the
/// work.
/// </summary>
public sealed class ViewModel_Receiving_EditModeDraftStateTests
{
    [Fact]
    public async Task HasUnsavedDraft_ShouldBeTrue_WhenARowDiffersFromItsSnapshot()
    {
        var harness = await CreateEditorAsync(CreatePersistedLoads(3), keepWorkflowDraft: false);

        harness.Editor.Loads[0].InitialLocation = "V-F0-99";

        harness.Editor.HasUnsavedChanges.Should().BeTrue();
        harness.Editor.HasUnsavedDraft.Should().BeTrue();
    }

    [Fact]
    public async Task HasUnsavedDraft_ShouldBeTrue_WhenTheChangedRowIsHiddenByAFilter()
    {
        var harness = await CreateEditorAsync(CreatePersistedLoads(3), keepWorkflowDraft: false);
        harness.Editor.Loads[0].InitialLocation = "V-F0-99";

        harness.Editor.SearchText = "NO-SUCH-PART";

        harness.Editor.Loads.Should().BeEmpty();
        harness.Editor.HasUnsavedChanges.Should().BeTrue();
        harness.Editor.HasUnsavedDraft.Should().BeTrue();
    }

    [Fact]
    public async Task HasUnsavedDraft_ShouldBeTrue_WhenAStagedDeletionIsHiddenByAFilter()
    {
        var loads = CreatePersistedLoads(3);
        var harness = await CreateEditorAsync(loads, keepWorkflowDraft: false);
        await TestSupport_EditModeViewModelFactory.StageDeletionAsync(
            harness.Editor,
            loads[0]
        );

        harness.Editor.SearchText = "NO-SUCH-PART";

        harness.Editor.Loads.Should().BeEmpty();
        harness.Editor.SaveCommand.CanExecute(null).Should().BeTrue();
        harness.Editor.HasUnsavedChanges.Should().BeTrue();
        harness.Editor.HasUnsavedDraft.Should().BeTrue();
    }

    [Fact]
    public async Task HasUnsavedDraft_ShouldBeTrue_WhenOnlyTheWorkflowDraftHoldsData()
    {
        var harness = await CreateEditorAsync(
            Array.Empty<Model_ReceivingLoad>(),
            keepWorkflowDraft: false
        );
        harness
            .Workflow.SetupGet(service => service.CurrentSession)
            .Returns(new Model_ReceivingSession { PoNumber = "TEST-PO-1" });

        harness.Editor.HasUnsavedChanges.Should().BeFalse();
        harness.Editor.HasUnsavedDraft.Should().BeTrue();
    }

    [Fact]
    public async Task HasUnsavedDraft_ShouldBeFalse_WhenTheEditorAndWorkflowAreClean()
    {
        var harness = await CreateEditorAsync(
            Array.Empty<Model_ReceivingLoad>(),
            keepWorkflowDraft: false
        );

        harness.Editor.HasUnsavedChanges.Should().BeFalse();
        harness.Editor.IsSavingChanges.Should().BeFalse();
        harness.Editor.HasUnsavedDraft.Should().BeFalse();
    }

    [Fact]
    public async Task HasUnsavedDraft_ShouldBeTrue_WhileTheEditorSaveIsRunning()
    {
        var mysql = new Mock<IService_MySQL_Receiving>();
        var harness = await CreateEditorAsync(
            TestSupport_EditModeViewModelFactory.CreateHistoryRows(2),
            keepWorkflowDraft: false,
            mysql: mysql,
            editLoadedSource: Enum_DataSourceType.History
        );
        harness.Editor.Loads[0].InitialLocation = "V-F0-99";
        var hold = HoldEditBatch(mysql);

        var saveTask = harness.Editor.SaveCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => harness.Editor.IsSavingChanges);

        harness.Editor.IsSavingChanges.Should().BeTrue();
        harness.Editor.HasUnsavedDraft.Should().BeTrue();

        hold.SetResult(EditBatchSuccess(1));
        await saveTask;
        harness.Editor.IsSavingChanges.Should().BeFalse();
    }

    [Fact]
    public async Task HasPendingDraftWork_ShouldBeTrue_WhenTheEditorHoldsAChangedRow()
    {
        var harness = await CreateEditorAsync(CreatePersistedLoads(3), keepWorkflowDraft: false);
        harness.Editor.Loads[0].InitialLocation = "V-F0-99";
        var workflowViewModel = await CreateWorkflowViewModelAsync(harness.Editor);

        workflowViewModel.HasPendingDraftWork.Should().BeTrue();
    }

    [Fact]
    public async Task HasPendingDraftWork_ShouldBeTrue_WhenTheEditorHoldsAStagedDeletionHiddenByAFilter()
    {
        var loads = CreatePersistedLoads(3);
        var harness = await CreateEditorAsync(loads, keepWorkflowDraft: false);
        await TestSupport_EditModeViewModelFactory.StageDeletionAsync(
            harness.Editor,
            loads[0]
        );
        harness.Editor.SearchText = "NO-SUCH-PART";
        var workflowViewModel = await CreateWorkflowViewModelAsync(harness.Editor);

        workflowViewModel.HasPendingDraftWork.Should().BeTrue();
    }

    [Fact]
    public async Task HasPendingDraftWork_ShouldBeTrue_WhenTheWorkflowDraftHoldsData()
    {
        var harness = await CreateEditorAsync(
            Array.Empty<Model_ReceivingLoad>(),
            keepWorkflowDraft: false
        );
        var workflowViewModel = await CreateWorkflowViewModelAsync(
            harness.Editor,
            sessionPoNumber: "TEST-PO-1"
        );

        workflowViewModel.HasPendingDraftWork.Should().BeTrue();
    }

    [Fact]
    public async Task HasPendingDraftWork_ShouldBeFalse_WhenNothingIsPending()
    {
        var harness = await CreateEditorAsync(
            Array.Empty<Model_ReceivingLoad>(),
            keepWorkflowDraft: false
        );
        var workflowViewModel = await CreateWorkflowViewModelAsync(harness.Editor);

        workflowViewModel.IsSaveInProgress.Should().BeFalse();
        workflowViewModel.HasPendingDraftWork.Should().BeFalse();
    }

    [Fact]
    public async Task IsSaveInProgress_ShouldBeTrue_WhenTheEditorSaveIsRunning()
    {
        var mysql = new Mock<IService_MySQL_Receiving>();
        var harness = await CreateEditorAsync(
            TestSupport_EditModeViewModelFactory.CreateHistoryRows(2),
            keepWorkflowDraft: false,
            mysql: mysql,
            editLoadedSource: Enum_DataSourceType.History
        );
        harness.Editor.Loads[0].InitialLocation = "V-F0-99";
        var hold = HoldEditBatch(mysql);
        var saveTask = harness.Editor.SaveCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => harness.Editor.IsSavingChanges);
        var workflowViewModel = await CreateWorkflowViewModelAsync(harness.Editor);

        workflowViewModel.IsSaveInProgress.Should().BeTrue();
        workflowViewModel.HasPendingDraftWork.Should().BeTrue();

        hold.SetResult(EditBatchSuccess(1));
        await saveTask;
        workflowViewModel.IsSaveInProgress.Should().BeFalse();
    }

    [Fact]
    public async Task IsSaveInProgress_ShouldBeTrue_WhenTheWorkflowStepIsSaving()
    {
        var harness = await CreateEditorAsync(
            Array.Empty<Model_ReceivingLoad>(),
            keepWorkflowDraft: false
        );
        var workflow = new Mock<IService_ReceivingWorkflow>();
        var workflowViewModel = await CreateWorkflowViewModelAsync(
            harness.Editor,
            workflow: workflow
        );
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.Saving);

        workflowViewModel.IsSaveInProgress.Should().BeTrue();
        workflowViewModel.HasPendingDraftWork.Should().BeTrue();
    }

    [Fact]
    public async Task EnterEditModeCommand_ShouldNotNavigate_WhenTheEditorSaveIsRunning()
    {
        var mysql = new Mock<IService_MySQL_Receiving>();
        var harness = await CreateEditorAsync(
            TestSupport_EditModeViewModelFactory.CreateHistoryRows(2),
            keepWorkflowDraft: false,
            mysql: mysql,
            editLoadedSource: Enum_DataSourceType.History
        );
        harness.Editor.Loads[0].InitialLocation = "V-F0-99";
        var hold = HoldEditBatch(mysql);
        var saveTask = harness.Editor.SaveCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => harness.Editor.IsSavingChanges);
        var workflow = new Mock<IService_ReceivingWorkflow>();
        var workflowViewModel = await CreateWorkflowViewModelAsync(
            harness.Editor,
            workflow: workflow
        );

        await workflowViewModel.EnterEditModeCommand.ExecuteAsync(null);

        workflow.Verify(service => service.ResetWorkflowAsync(), Times.Never);
        workflow.Verify(
            service => service.GoToStep(Enum_ReceivingWorkflowStep.EditMode),
            Times.Never
        );
        harness.Editor.IsSavingChanges.Should().BeTrue();

        hold.SetResult(EditBatchSuccess(1));
        await saveTask;
    }

    [Fact]
    public async Task EnterEditModeCommand_ShouldNavigateWithoutPrompt_WhenNothingIsPending()
    {
        var harness = await CreateEditorAsync(
            Array.Empty<Model_ReceivingLoad>(),
            keepWorkflowDraft: false
        );
        var workflow = new Mock<IService_ReceivingWorkflow>();
        var workflowViewModel = await CreateWorkflowViewModelAsync(
            harness.Editor,
            workflow: workflow,
            confirmModeChange: true
        );

        await workflowViewModel.EnterEditModeCommand.ExecuteAsync(null);

        workflow.Verify(service => service.ResetWorkflowAsync(), Times.Once);
        workflow.Verify(
            service => service.GoToStep(Enum_ReceivingWorkflowStep.EditMode),
            Times.Once
        );
    }

    [Fact]
    public async Task EnterEditModeCommand_ShouldKeepTheDraft_WhenThePendingWorkRefusesTheModeChange()
    {
        var loads = CreatePersistedLoads(3);
        var harness = await CreateEditorAsync(loads, keepWorkflowDraft: false);
        await TestSupport_EditModeViewModelFactory.StageDeletionAsync(
            harness.Editor,
            loads[0]
        );
        harness.Editor.SearchText = "NO-SUCH-PART";
        var workflow = new Mock<IService_ReceivingWorkflow>();
        var workflowViewModel = await CreateWorkflowViewModelAsync(
            harness.Editor,
            workflow: workflow,
            confirmModeChange: true
        );

        await workflowViewModel.EnterEditModeCommand.ExecuteAsync(null);

        workflow.Verify(service => service.ResetWorkflowAsync(), Times.Never);
        workflow.Verify(
            service => service.GoToStep(Enum_ReceivingWorkflowStep.EditMode),
            Times.Never
        );
        harness.Editor.HasUnsavedDraft.Should().BeTrue();
        workflowViewModel.HasPendingDraftWork.Should().BeTrue();
    }

    [Fact]
    public async Task LoadFromCurrentLabelsCommand_ShouldKeepTheWork_WhenTheOperatorChoosesToStay()
    {
        var loads = CreatePersistedLoads(3);
        var mysql = new Mock<IService_MySQL_Receiving>();
        var queueRows = TestSupport_EditModeViewModelFactory.CreateQueueRows(2);
        mysql
            .Setup(service => service.GetCurrentLabelDataAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(queueRows));
        var harness = await CreateEditorAsync(loads, keepWorkflowDraft: false, mysql: mysql);
        await TestSupport_EditModeViewModelFactory.StageDeletionAsync(
            harness.Editor,
            loads[0]
        );
        harness.Editor.ConfirmDiscardPendingEdits = () => Task.FromResult(false);

        await harness.Editor.LoadFromCurrentLabelsCommand.ExecuteAsync(null);

        mysql.Verify(service => service.GetCurrentLabelDataAsync(), Times.Never);
        harness.Editor.CurrentDataSource.Should().Be(Enum_DataSourceType.Memory);
        harness.Editor.HasUnsavedDraft.Should().BeTrue();
        harness.Editor.SaveCommand.CanExecute(null).Should().BeTrue();
    }

    private static List<Model_ReceivingLoad> CreatePersistedLoads(int count)
    {
        return Enumerable
            .Range(1, count)
            .Select(index =>
                TestSupport_EditModeViewModelFactory.CreatePersistedRow(
                    loadNumber: index,
                    loadId: Guid.NewGuid(),
                    weightQuantity: 1000m * index
                )
            )
            .ToList();
    }

    private static async Task<EditorHarness> CreateEditorAsync(
        IEnumerable<Model_ReceivingLoad> loads,
        bool keepWorkflowDraft,
        Mock<IService_MySQL_Receiving>? mysql = null,
        Enum_DataSourceType editLoadedSource = Enum_DataSourceType.Memory
    )
    {
        var loadList = loads.ToList();
        var workflow = new Mock<IService_ReceivingWorkflow>();
        var editor = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loadList,
            mysqlService: mysql?.Object,
            workflow: workflow
        );

        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_ReceivingSession
                {
                    Loads = keepWorkflowDraft ? loadList : new List<Model_ReceivingLoad>(),
                }
            );

        if (editLoadedSource != Enum_DataSourceType.Memory)
        {
            editor.CurrentDataSource = editLoadedSource;
        }

        return new EditorHarness(editor, workflow);
    }

    private static TaskCompletionSource<Model_Dao_Result<Model_ReceivingEditBatchResult>> HoldEditBatch(
        Mock<IService_MySQL_Receiving> mysql
    )
    {
        var hold = new TaskCompletionSource<Model_Dao_Result<Model_ReceivingEditBatchResult>>();
        mysql
            .Setup(service =>
                service.ApplyEditBatchAsync(
                    It.IsAny<Enum_DataSourceType>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>(),
                    It.IsAny<IReadOnlyDictionary<string, IReadOnlyList<string>>>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()
                )
            )
            .Returns(hold.Task);
        return hold;
    }

    private static Model_Dao_Result<Model_ReceivingEditBatchResult> EditBatchSuccess(int updated)
    {
        return Model_Dao_Result_Factory.Success(
            new Model_ReceivingEditBatchResult
            {
                ConfirmedUpdateCount = updated,
                ConfirmedDeleteCount = 0,
            }
        );
    }

    private static async Task<ViewModel_Receiving_Workflow> CreateWorkflowViewModelAsync(
        ViewModel_Receiving_EditMode editor,
        Mock<IService_ReceivingWorkflow>? workflow = null,
        bool confirmModeChange = false,
        string? sessionPoNumber = null
    )
    {
        workflow ??= new Mock<IService_ReceivingWorkflow>();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.POEntry);
        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_ReceivingSession { PoNumber = sessionPoNumber ?? string.Empty }
            );
        workflow.Setup(service => service.StartWorkflowAsync()).ReturnsAsync(true);
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);

        var registry = new Mock<IService_ViewModelRegistry>();
        registry
            .Setup(service => service.GetViewModels<ViewModel_Receiving_EditMode>())
            .Returns(new[] { editor });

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
        receivingSettings
            .Setup(service => service.GetBoolAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(confirmModeChange);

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
            new Mock<IService_Notification>().Object
        );
        await Task.Delay(25);
        return viewModel;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 200 && !condition(); attempt++)
        {
            await Task.Delay(10);
        }
    }

    private sealed record EditorHarness(
        ViewModel_Receiving_EditMode Editor,
        Mock<IService_ReceivingWorkflow> Workflow
    );
}
