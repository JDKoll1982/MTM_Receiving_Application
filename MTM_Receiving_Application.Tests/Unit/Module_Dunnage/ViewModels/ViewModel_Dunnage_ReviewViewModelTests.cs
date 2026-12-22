using System.Collections.ObjectModel;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Enums;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Tests.Unit.Module_Dunnage.ViewModels;

public sealed class ViewModel_Dunnage_ReviewViewModelTests
{
    [Fact]
    public async Task StartNewEntryAsync_ShouldRestartWorkflowUsingDefaultModeResolution_WhenNoModeIsOverridden()
    {
        var workflowService = new Mock<IService_DunnageWorkflow>();
        workflowService
            .SetupGet(service => service.CurrentSession)
            .Returns(new Model_DunnageSession());
        workflowService.Setup(service => service.StartWorkflowAsync()).ReturnsAsync(true);

        var viewModel = CreateViewModel(workflowService.Object, new Mock<IService_InforVisual>().Object);

        await viewModel.StartNewEntryCommand.ExecuteAsync(null);

        workflowService.Verify(service => service.StartWorkflowAsync(), Times.Once);
        workflowService.Verify(
            service => service.GoToStep(It.IsAny<Enum_DunnageWorkflowStep>()),
            Times.Never
        );
        workflowService.Verify(service => service.ClearSession(), Times.Never);
    }

    [Fact]
    public async Task LoadSessionLoadsAsync_ShouldNormalizeCurrentLoadPoAndShowVendor_WhenPoExists()
    {
        var workflowService = new Mock<IService_DunnageWorkflow>();
        workflowService
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_DunnageSession
                {
                    Loads = new ObservableCollection<Model_DunnageLoad>
                    {
                        new() { PartId = "DUN-100", PoNumber = "62450" },
                    },
                }
            );

        var inforVisualService = new Mock<IService_InforVisual>();
        inforVisualService
            .Setup(service => service.GetPOWithPartsAsync("PO-062450"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPO?>(
                    new Model_InforVisualPO
                    {
                        PONumber = "PO-062450",
                        Vendor = "Precision Plating Inc.",
                    }
                )
            );

        var viewModel = CreateViewModel(workflowService.Object, inforVisualService.Object);

        await viewModel.LoadSessionLoadsAsync();

        viewModel.CurrentLoad.Should().NotBeNull();
        viewModel.CurrentLoad!.PoNumber.Should().Be("PO-062450");
        viewModel.CurrentVendorName.Should().Be("Precision Plating Inc.");
        viewModel.CurrentVendorErrorMessage.Should().BeEmpty();
        viewModel.HasCurrentVendorState.Should().BeTrue();
    }

    [Fact]
    public async Task LoadSessionLoadsAsync_ShouldShowNotFoundMessage_WhenPoFormatIsValidButPoDoesNotExist()
    {
        var workflowService = new Mock<IService_DunnageWorkflow>();
        workflowService
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_DunnageSession
                {
                    Loads = new ObservableCollection<Model_DunnageLoad>
                    {
                        new() { PartId = "DUN-100", PoNumber = "PO-066866" },
                    },
                }
            );

        var inforVisualService = new Mock<IService_InforVisual>();
        inforVisualService
            .Setup(service => service.GetPOWithPartsAsync("PO-066866"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<Model_InforVisualPO?>(null));

        var viewModel = CreateViewModel(workflowService.Object, inforVisualService.Object);

        await viewModel.LoadSessionLoadsAsync();

        viewModel.CurrentVendorName.Should().BeEmpty();
        viewModel.CurrentVendorErrorMessage.Should().Be("PO-066866 was not found in Infor Visual.");
        viewModel.HasCurrentVendorState.Should().BeTrue();
    }

    [Fact]
    public async Task LoadSessionLoadsAsync_ShouldHideVendorState_WhenPoIsMalformed()
    {
        var workflowService = new Mock<IService_DunnageWorkflow>();
        workflowService
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_DunnageSession
                {
                    Loads = new ObservableCollection<Model_DunnageLoad>
                    {
                        new() { PartId = "DUN-100", PoNumber = "Nothing Entered" },
                    },
                }
            );

        var inforVisualService = new Mock<IService_InforVisual>();
        var viewModel = CreateViewModel(workflowService.Object, inforVisualService.Object);

        await viewModel.LoadSessionLoadsAsync();

        viewModel.CurrentVendorName.Should().BeEmpty();
        viewModel.CurrentVendorErrorMessage.Should().BeEmpty();
        viewModel.HasCurrentVendorState.Should().BeFalse();
        inforVisualService.Verify(
            service => service.GetPOWithPartsAsync(It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task SaveAllCommand_ShouldAdvanceToComplete_WhenTheWorkflowSaveSucceeds()
    {
        var workflowService = new Mock<IService_DunnageWorkflow>();
        workflowService
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_DunnageSession
                {
                    Loads = new ObservableCollection<Model_DunnageLoad>
                    {
                        new() { PartId = "TEST-A", Quantity = 2 },
                    },
                }
            );
        workflowService
            .Setup(service => service.SaveSessionAsync())
            .ReturnsAsync(
                new Model_SaveResult
                {
                    IsSuccess = true,
                    DatabaseSuccess = true,
                    LabelQueueSuccess = true,
                    RecordsSaved = 1,
                }
            );

        var viewModel = CreateViewModel(workflowService.Object, new Mock<IService_InforVisual>().Object);

        await viewModel.SaveAllCommand.ExecuteAsync(null);

        workflowService.Verify(service => service.GoToStep(Enum_DunnageWorkflowStep.Complete), Times.Once);
    }

    [Fact]
    public async Task SaveAllCommand_ShouldStayOnReview_WhenTheWorkflowSaveFails()
    {
        var workflowService = new Mock<IService_DunnageWorkflow>();
        workflowService
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_DunnageSession
                {
                    Loads = new ObservableCollection<Model_DunnageLoad>
                    {
                        new() { PartId = "TEST-A", Quantity = 2 },
                    },
                }
            );
        workflowService
            .Setup(service => service.SaveSessionAsync())
            .ReturnsAsync(new Model_SaveResult { IsSuccess = false, ErrorMessage = "database offline" });

        var viewModel = CreateViewModel(workflowService.Object, new Mock<IService_InforVisual>().Object);

        await viewModel.SaveAllCommand.ExecuteAsync(null);

        workflowService.Verify(
            service => service.GoToStep(It.IsAny<Enum_DunnageWorkflowStep>()),
            Times.Never
        );
    }

    private static ViewModel_Dunnage_Review CreateViewModel(
        IService_DunnageWorkflow workflowService,
        IService_InforVisual inforVisualService
    )
    {
        return new ViewModel_Dunnage_Review(
            workflowService,
            inforVisualService,
            new Mock<IService_Help>().Object,
            new Mock<IService_ViewModelRegistry>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }
}
