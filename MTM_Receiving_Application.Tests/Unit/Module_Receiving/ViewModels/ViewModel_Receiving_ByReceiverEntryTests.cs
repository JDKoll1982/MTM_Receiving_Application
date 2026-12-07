using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

public sealed class ViewModel_Receiving_ByReceiverEntryTests
{
    [Fact]
    public async Task EnterByReceiverModeCommand_ShouldResetAndOpenReceiverSelection_WhenCurrentStepIsPOEntry()
    {
        var workflow = CreateWorkflowMock(Enum_ReceivingWorkflowStep.POEntry);
        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        viewModel.EnterByReceiverModeCommand.Execute(null);
        await Task.Delay(25);

        workflow.Verify(service => service.ResetWorkflowAsync(), Times.Once);
        workflow.Verify(
            service => service.GoToStep(Enum_ReceivingWorkflowStep.ReceiverSelection),
            Times.Once
        );
    }

    [Fact]
    public async Task StepChanged_ShouldShowReceiverSelectionAndHidePOEntry_WhenStepIsReceiverSelection()
    {
        var step = Enum_ReceivingWorkflowStep.POEntry;
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow.SetupGet(service => service.CurrentStep).Returns(() => step);
        workflow.Setup(service => service.ResetWorkflowAsync()).Returns(Task.CompletedTask);
        workflow.Setup(service => service.StartWorkflowAsync()).ReturnsAsync(true);
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        workflow.Raise(service => service.StepChanged += null, workflow.Object, EventArgs.Empty);

        step = Enum_ReceivingWorkflowStep.ReceiverSelection;
        workflow.Raise(service => service.StepChanged += null, workflow.Object, EventArgs.Empty);

        viewModel.IsReceiverSelectionVisible.Should().BeTrue();
        viewModel.IsPOEntryVisible.Should().BeFalse();
    }

    [Fact]
    public async Task EnterGuidedModeCommand_ShouldOpenPOEntry_WhenCurrentStepIsReceiverSelection()
    {
        var workflow = CreateWorkflowMock(Enum_ReceivingWorkflowStep.ReceiverSelection);
        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        viewModel.EnterGuidedModeCommand.Execute(null);
        await Task.Delay(25);

        workflow.Verify(service => service.ResetWorkflowAsync(), Times.Once);
        workflow.Verify(
            service => service.GoToStep(Enum_ReceivingWorkflowStep.POEntry),
            Times.Once
        );
    }

    private static Mock<IService_ReceivingWorkflow> CreateWorkflowMock(
        Enum_ReceivingWorkflowStep step
    )
    {
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow.SetupGet(service => service.CurrentStep).Returns(step);
        workflow.Setup(service => service.ResetWorkflowAsync()).Returns(Task.CompletedTask);
        workflow.Setup(service => service.StartWorkflowAsync()).ReturnsAsync(true);
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);
        return workflow;
    }

    private static ViewModel_Receiving_Workflow CreateViewModel(
        Mock<IService_ReceivingWorkflow> workflow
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

        var lotMarking = new Mock<IService_Tool_LotMarking>();
        lotMarking
            .Setup(service => service.GetEnabledPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<
                        MTM_Receiving_Application.Module_ShipRec_Tools.Models.Model_Tool_LotMarkingScope
                    >()
                )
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
            lotMarking.Object,
            new Mock<IService_UserPreferences>().Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_Notification>().Object
        );
    }
}
