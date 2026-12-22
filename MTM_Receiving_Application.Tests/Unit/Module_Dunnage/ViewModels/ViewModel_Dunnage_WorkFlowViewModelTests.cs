using FluentAssertions;
using Material.Icons;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Enums;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Tests.Unit.Module_Dunnage.ViewModels;

public sealed class ViewModel_Dunnage_WorkFlowViewModelTests
{
    [Fact]
    public async Task Constructor_ShouldStartWorkflow_Async()
    {
        var workflow = CreateWorkflowMock();

        _ = CreateViewModel(workflow);
        await Task.Delay(25);

        workflow.Verify(service => service.StartWorkflowAsync(), Times.Once);
    }

    [Fact]
    public async Task StepChanged_ShouldShowImageSearchAndUpdateHeaderTitle_WhenTheStepBecomesImagePartSearch()
    {
        var workflow = CreateWorkflowMock();
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.TypeSelection;
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        currentStep = Enum_DunnageWorkflowStep.ImagePartSearch;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel.IsImagePartSearchVisible.Should().BeTrue();
        viewModel.CurrentHeaderTitle.Should().Be("Non-Inventoried Labels - Search Parts by Image");
        viewModel.CurrentHeaderContextTitle.Should().BeNull();
    }

    [Fact]
    public async Task StepChanged_ShouldExposePartSelectionHeaderContext_WhenTheStepBecomesPartSelection()
    {
        var workflow = CreateWorkflowMock();
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.TypeSelection;
        var session = new Model_DunnageSession
        {
            SelectedTypeName = "Bags",
            SelectedType = new Model_DunnageType { Icon = "PackageVariantClosed" },
        };

        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);
        workflow.SetupGet(service => service.CurrentSession).Returns(session);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        currentStep = Enum_DunnageWorkflowStep.PartSelection;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel.IsPartSelectionVisible.Should().BeTrue();
        viewModel.CurrentHeaderTitle.Should().Be("Non-Inventoried Labels - Select Part");
        viewModel.CurrentHeaderContextTitle.Should().Be("Select Part - Bags");
        viewModel
            .CurrentHeaderContextSubtitle.Should()
            .Be(
                "Use the search function to quickly find parts. Parts with a green badge are tracked in inventory."
            );
        viewModel.CurrentHeaderContextIconKind.Should().Be(MaterialIconKind.PackageVariantClosed);
    }

    [Fact]
    public async Task StepChanged_ShouldExposeQuantityEntryHeaderContext_WhenTheStepBecomesQuantityEntry()
    {
        var workflow = CreateWorkflowMock();
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.TypeSelection;

        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        currentStep = Enum_DunnageWorkflowStep.QuantityEntry;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel.IsQuantityEntryVisible.Should().BeTrue();
        viewModel.CurrentHeaderContextTitle.Should().Be("Enter Loads");
        viewModel
            .CurrentHeaderContextSubtitle.Should()
            .Be("Set the number of loads and enter the quantity for each load.");
        viewModel.CurrentHeaderContextIconKind.Should().BeNull();
    }

    [Fact]
    public async Task StepChanged_ShouldExposeDetailsEntryHeaderContext_WhenTheStepBecomesDetailsEntry()
    {
        var workflow = CreateWorkflowMock();
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.TypeSelection;

        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        currentStep = Enum_DunnageWorkflowStep.DetailsEntry;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel.IsDetailsEntryVisible.Should().BeTrue();
        viewModel.CurrentHeaderContextTitle.Should().Be("Enter Details");
        viewModel
            .CurrentHeaderContextSubtitle.Should()
            .Be(
                "Enter the PO number, confirm the location, and review per-load details before saving."
            );
        viewModel.CurrentHeaderContextIconKind.Should().BeNull();
    }

    [Fact]
    public async Task NavigationLockChanged_ShouldUpdateCanNavigate_WhenTheWorkflowLocksNavigation()
    {
        var workflow = CreateWorkflowMock();
        var isLocked = false;
        workflow.SetupGet(service => service.IsNavigationLocked).Returns(() => isLocked);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        viewModel.CanNavigate.Should().BeTrue();

        isLocked = true;
        workflow.Raise(
            service => service.NavigationLockChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel.CanNavigate.Should().BeFalse();
    }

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
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.ImagePartSearch;
        var hasActiveLabelData = true;

        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);
        workflow
            .Setup(service => service.HasActiveLabelDataAsync())
            .ReturnsAsync(() => hasActiveLabelData);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        viewModel.CanClearLabelData.Should().BeTrue();

        hasActiveLabelData = false;
        currentStep = Enum_DunnageWorkflowStep.TypeSelection;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );
        await Task.Delay(25);

        viewModel.CanClearLabelData.Should().BeFalse();
    }

    [Fact]
    public async Task Deactivate_ShouldIgnoreStepChanges_WhenDeactivated()
    {
        var workflow = CreateWorkflowMock();
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.ImagePartSearch;
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );
        viewModel.IsImagePartSearchVisible.Should().BeTrue();

        viewModel.Deactivate();
        currentStep = Enum_DunnageWorkflowStep.Review;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel.IsImagePartSearchVisible.Should().BeTrue();
        viewModel.IsReviewVisible.Should().BeFalse();
    }

    [Fact]
    public async Task StepChanged_ShouldPointTheHeaderStepBar_AtTheCurrentWalkStep()
    {
        var workflow = CreateWorkflowMock();
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.ImagePartSearch;
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        viewModel
            .IsHeaderStepBarVisible.Should()
            .BeFalse("image search is not part of the walk");
        viewModel.HeaderStepBarIndex.Should().Be(-1);

        currentStep = Enum_DunnageWorkflowStep.DetailsEntry;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel.IsHeaderStepBarVisible.Should().BeTrue();
        viewModel
            .HeaderStepBarSteps.Should()
            .Equal("Type", "Part", "Loads", "Details", "Review");
        viewModel
            .HeaderStepBarIndex.Should()
            .Be(3, "Enter Details is the fourth step of the walk");
    }

    [Fact]
    public async Task StepChanged_ShouldHideTheHeaderStepBar_WhenTheModeIsNotAWalk()
    {
        var workflow = CreateWorkflowMock();
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.Review;
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);
        viewModel.IsHeaderStepBarVisible.Should().BeTrue();

        currentStep = Enum_DunnageWorkflowStep.EditMode;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel
            .IsHeaderStepBarVisible.Should()
            .BeFalse("edit mode is not part of the walk");
        viewModel.HeaderStepBarIndex.Should().Be(-1);
    }

    [Fact]
    public async Task StepChanged_ShouldShowCompletionAndOfferPrinting_WhenALabelledPartSaved()
    {
        var workflow = CreateWorkflowMock();
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.Review;
        var session = new Model_DunnageSession
        {
            SelectedPart = new Model_DunnagePart { PartId = "TEST-LABEL", RequiresLabel = true },
        };
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);
        workflow.SetupGet(service => service.CurrentSession).Returns(session);
        workflow
            .SetupGet(service => service.LastSaveResult)
            .Returns(
                new Model_SaveResult
                {
                    IsSuccess = true,
                    DatabaseSuccess = true,
                    LabelQueueSuccess = true,
                    RecordsSaved = 3,
                }
            );

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        currentStep = Enum_DunnageWorkflowStep.Complete;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel.IsCompleteVisible.Should().BeTrue();
        viewModel.CanPrintLabels.Should().BeTrue();
        viewModel.IsNoLabelPart.Should().BeFalse();
        viewModel.ShellActions.Back.Label.Should().Be("Start New Entry");
        viewModel.ShellActions.Next.IsVisible.Should().BeFalse();
    }

    [Fact]
    public async Task StepChanged_ShouldHidePrintingAndShowNoLabelNote_WhenTheSavedPartRequiresNoLabel()
    {
        var workflow = CreateWorkflowMock();
        Enum_DunnageWorkflowStep currentStep = Enum_DunnageWorkflowStep.Review;
        var session = new Model_DunnageSession
        {
            SelectedPart = new Model_DunnagePart { PartId = "TEST-NOLABEL", RequiresLabel = false },
        };
        workflow.SetupGet(service => service.CurrentStep).Returns(() => currentStep);
        workflow.SetupGet(service => service.CurrentSession).Returns(session);
        workflow
            .SetupGet(service => service.LastSaveResult)
            .Returns(
                new Model_SaveResult
                {
                    IsSuccess = true,
                    DatabaseSuccess = true,
                    LabelQueueSuccess = true,
                    RecordsSaved = 2,
                }
            );

        var viewModel = CreateViewModel(workflow);
        await Task.Delay(25);

        currentStep = Enum_DunnageWorkflowStep.Complete;
        workflow.Raise(
            service => service.StepChanged += null,
            workflow.Object,
            System.EventArgs.Empty
        );

        viewModel.IsCompleteVisible.Should().BeTrue();
        viewModel.IsNoLabelPart.Should().BeTrue();
        viewModel.CanPrintLabels.Should().BeFalse();
        viewModel.ShowCompletionNoLabelNote.Should().BeTrue();
    }

    private static Mock<IService_DunnageWorkflow> CreateWorkflowMock()
    {
        var workflow = new Mock<IService_DunnageWorkflow>();
        workflow.SetupGet(service => service.CurrentSession).Returns(new Model_DunnageSession());
        workflow.Setup(service => service.StartWorkflowAsync()).ReturnsAsync(true);
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);
        workflow.Setup(service => service.HasUnsavedData()).Returns(false);

        return workflow;
    }

    private static ViewModel_Dunnage_WorkFlowViewModel CreateViewModel(
        Mock<IService_DunnageWorkflow> workflow
    )
    {
        return new ViewModel_Dunnage_WorkFlowViewModel(
            workflow.Object,
            new Mock<IService_DunnageSettings>().Object,
            new Mock<IService_LabelViewLauncher>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Window>().Object,
            new Mock<IService_Notification>().Object,
            new Mock<IService_Dispatcher>().Object,
            new Mock<IService_UserPreferences>().Object,
            new Mock<IService_Help>().Object,
            new Mock<IService_UserSessionManager>().Object,
            labelPathResolver: new Mock<IService_SettingsLabelPathResolver>().Object
        );
    }
}


