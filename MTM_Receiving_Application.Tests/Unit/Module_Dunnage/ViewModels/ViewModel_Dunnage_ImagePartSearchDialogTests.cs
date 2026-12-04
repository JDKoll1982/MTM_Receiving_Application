using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Enums;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.Settings;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Dunnage.ViewModels;

public sealed class ViewModel_Dunnage_ImagePartSearchDialogTests
{
    [Fact]
    public async Task LoadPartsAsync_ShouldOnlyDisplayPartsWithImages_InPartIdOrder()
    {
        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>
                    {
                        new()
                        {
                            PartId = "PART-200",
                            DunnageTypeName = "Bins",
                            ImagePath = "Images/part200.png",
                        },
                        new()
                        {
                            PartId = "PART-100",
                            DunnageTypeName = "Bags",
                            ImagePath = "Images/part100.png",
                        },
                        new()
                        {
                            PartId = "PART-300",
                            DunnageTypeName = "Wrap",
                            ImagePath = string.Empty,
                        },
                    }
                )
            );

        var viewModel = CreateViewModel(dunnageService: dunnageService);

        await viewModel.LoadPartsCommand.ExecuteAsync(null);

        viewModel.DisplayedParts.Select(part => part.PartId).Should().Equal("PART-100", "PART-200");
        viewModel.HasNoResults.Should().BeFalse();
    }

    [Fact]
    public async Task Constructor_ShouldRefreshParts_WhenImageSearchIsAlreadyTheCurrentStep()
    {
        var loadedParts = new List<Model_DunnagePart>
        {
            new()
            {
                PartId = "PART-100",
                DunnageTypeName = "Bags",
                ImagePath = "Images/part100.png",
            },
        };

        var loadTriggered = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(loadedParts))
            .Callback(() => loadTriggered.TrySetResult(true));

        var workflow = new Mock<IService_DunnageWorkflow>();
        workflow.SetupGet(service => service.CurrentSession).Returns(new Model_DunnageSession());
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_DunnageWorkflowStep.ImagePartSearch);

        var viewModel = CreateViewModel(dunnageService, workflow);

        await loadTriggered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await Task.Yield();

        viewModel.DisplayedParts.Select(part => part.PartId).Should().Equal("PART-100");
        dunnageService.Verify(service => service.GetAllPartsAsync(), Times.Once);
    }

    [Fact]
    public async Task FilterText_ShouldMatchUserDefinedVariablesAndSavedQuantityType_WhenThePartHasSavedVariables()
    {
        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>
                    {
                        new()
                        {
                            PartId = "PART-100",
                            DunnageTypeName = "Bags",
                            QuantityType = "Each",
                            Udc1 = "Blue",
                            Udc2 = "12 x 18",
                            ImagePath = "Images/part100.png",
                        },
                        new()
                        {
                            PartId = "PART-200",
                            DunnageTypeName = "Shrink Wrap",
                            QuantityType = "Roll",
                            Udc1 = "Clear",
                            ImagePath = "Images/part200.png",
                        },
                    }
                )
            );

        var viewModel = CreateViewModel(dunnageService: dunnageService);
        await viewModel.LoadPartsCommand.ExecuteAsync(null);

        viewModel.FilterText = "12 x 18";
        viewModel.DisplayedParts.Should().ContainSingle(part => part.PartId == "PART-100");

        viewModel.FilterText = "roll";
        viewModel.DisplayedParts.Should().ContainSingle(part => part.PartId == "PART-200");

        viewModel.FilterText = "clear";
        viewModel.DisplayedParts.Should().ContainSingle(part => part.PartId == "PART-200");
    }

    [Fact]
    public async Task FilterText_ShouldMatch_InventoryTypeAndAdditionalNotes()
    {
        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>
                    {
                        new()
                        {
                            PartId = "PART-100",
                            DunnageTypeName = "Bags",
                            ImagePath = "Images/part100.png",
                        },
                        new()
                        {
                            PartId = "PART-200",
                            DunnageTypeName = "Bins",
                            ImagePath = "Images/part200.png",
                        },
                    }
                )
            );
        dunnageService
            .Setup(service => service.GetAllInventoriedPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InventoriedDunnage>
                    {
                        new()
                        {
                            PartId = "PART-100",
                            InventoryMethod = "Not Inventoried",
                            Notes = "Kept near dock door",
                        },
                        new()
                        {
                            PartId = "PART-200",
                            InventoryMethod = "Inventoried",
                            Notes = "Cycle count weekly",
                        },
                    }
                )
            );

        var viewModel = CreateViewModel(dunnageService: dunnageService);
        await viewModel.LoadPartsCommand.ExecuteAsync(null);

        viewModel.FilterText = "not inventoried";
        viewModel.DisplayedParts.Should().ContainSingle(part => part.PartId == "PART-100");

        viewModel.FilterText = "cycle count";
        viewModel.DisplayedParts.Should().ContainSingle(part => part.PartId == "PART-200");
    }

    [Fact]
    public async Task FilterText_ShouldStillFilter_ByPartTypeOrLocation()
    {
        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>
                    {
                        new()
                        {
                            PartId = "PART-100",
                            DunnageTypeName = "Bags",
                            HomeLocation = "A-01",
                            ImagePath = "Images/part100.png",
                        },
                        new()
                        {
                            PartId = "PART-200",
                            DunnageTypeName = "Shrink Wrap",
                            HomeLocation = "B-09",
                            ImagePath = "Images/part200.png",
                        },
                    }
                )
            );

        var viewModel = CreateViewModel(dunnageService: dunnageService);
        await viewModel.LoadPartsCommand.ExecuteAsync(null);

        viewModel.FilterText = "wrap";

        viewModel.DisplayedParts.Should().ContainSingle(part => part.PartId == "PART-200");

        viewModel.FilterText = "A-01";

        viewModel.DisplayedParts.Should().ContainSingle(part => part.PartId == "PART-100");
    }

    [Fact]
    public async Task SelectPartAsync_ShouldPopulateSessionAndNavigate_ToPartSelection()
    {
        var session = new Model_DunnageSession();
        var workflow = new Mock<IService_DunnageWorkflow>();
        workflow.SetupGet(service => service.CurrentSession).Returns(session);

        var selectedType = new Model_DunnageType { Id = 8, TypeName = "Shrink Wrap" };

        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetTypeByIdAsync(8))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(selectedType));

        var viewModel = CreateViewModel(dunnageService, workflow, session);
        var part = new Model_DunnagePart
        {
            PartId = "PART-500",
            TypeId = 8,
            DunnageTypeName = "Shrink Wrap",
        };

        await viewModel.SelectPartCommand.ExecuteAsync(part);

        session.SelectedPart.Should().Be(part);
        session.SelectedTypeId.Should().Be(8);
        session.SelectedTypeName.Should().Be("Shrink Wrap");
        session.SelectedType.Should().Be(selectedType);
        workflow.Verify(
            service => service.GoToStep(Enum_DunnageWorkflowStep.PartSelection),
            Times.Once
        );
    }

    [Fact]
    public async Task HandleShowPartsWithoutImagesChangedAsync_ShouldShowAllParts_WhenToggledOn()
    {
        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>
                    {
                        new()
                        {
                            PartId = "PART-100",
                            DunnageTypeName = "Bags",
                            ImagePath = "Images/part100.png",
                        },
                        new()
                        {
                            PartId = "PART-300",
                            DunnageTypeName = "Wrap",
                            ImagePath = string.Empty,
                        },
                    }
                )
            );

        var viewModel = CreateViewModel(dunnageService: dunnageService);

        await viewModel.HandleShowPartsWithoutImagesChangedAsync(true);
        await viewModel.LoadPartsCommand.ExecuteAsync(null);

        viewModel.DisplayedParts.Select(part => part.PartId).Should().Equal("PART-100", "PART-300");
        viewModel.HasNoResults.Should().BeFalse();
    }

    [Fact]
    public async Task HandleShowPartsWithoutImagesChangedAsync_ShouldPersistPreference_WhenToggledOn()
    {
        var dunnageSettings = new Mock<IService_DunnageSettings>();
        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(service => service.CurrentSession)
            .Returns(new Model_UserSession { User = new Model_User { EmployeeNumber = 42 } });

        var viewModel = CreateViewModel(
            dunnageSettings: dunnageSettings,
            sessionManager: sessionManager
        );

        await viewModel.HandleShowPartsWithoutImagesChangedAsync(true);

        dunnageSettings.Verify(
            service =>
                service.SaveStringAsync(
                    DunnageSettingsKeys.UserPreferences.ShowPartsWithoutImages,
                    "true",
                    42
                ),
            Times.Once
        );
        viewModel.ShowPartsWithoutImages.Should().BeTrue();
    }

    [Fact]
    public async Task HandleShowPartsWithoutImagesChangedAsync_ShouldNotPersist_WhenValueUnchanged()
    {
        var dunnageSettings = new Mock<IService_DunnageSettings>();
        var viewModel = CreateViewModel(dunnageSettings: dunnageSettings);

        await viewModel.HandleShowPartsWithoutImagesChangedAsync(false);

        dunnageSettings.Verify(
            service => service.SaveStringAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>()),
            Times.Never
        );
    }

    [Fact]
    public async Task HandleShowPartsWithoutImagesChangedAsync_ShouldFilterOutImageLessParts_WhenToggledOff()
    {
        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>
                    {
                        new()
                        {
                            PartId = "PART-100",
                            DunnageTypeName = "Bags",
                            ImagePath = "Images/part100.png",
                        },
                        new()
                        {
                            PartId = "PART-300",
                            DunnageTypeName = "Wrap",
                            ImagePath = string.Empty,
                        },
                    }
                )
            );

        var viewModel = CreateViewModel(dunnageService: dunnageService);

        await viewModel.HandleShowPartsWithoutImagesChangedAsync(true);
        await viewModel.LoadPartsCommand.ExecuteAsync(null);
        await viewModel.HandleShowPartsWithoutImagesChangedAsync(false);

        viewModel.DisplayedParts.Select(part => part.PartId).Should().Equal("PART-100");
    }

    [Fact]
    public async Task SetGridPageSize_ShouldLandOnThePageHoldingTheCurrentCard_WhenTheGridShrinks()
    {
        var dunnageService = CreateDunnageServiceWithParts(20);
        var viewModel = CreateViewModel(dunnageService: dunnageService);
        await viewModel.LoadPartsCommand.ExecuteAsync(null);

        viewModel.GoToPageIndex(2);
        viewModel.SetGridPageSize(4);

        viewModel.TotalPages.Should().Be(5);
        viewModel.CurrentPage.Should().Be(5);
        viewModel.SelectedPageIndex.Should().Be(4);
        viewModel
            .DisplayedParts.Select(part => part.PartId)
            .Should()
            .Equal("PART-017", "PART-018", "PART-019", "PART-020");
    }

    [Fact]
    public async Task SetGridPageSize_ShouldClampToTheLastPage_WhenTheGridGrows()
    {
        var dunnageService = CreateDunnageServiceWithParts(20);
        var viewModel = CreateViewModel(dunnageService: dunnageService);
        await viewModel.LoadPartsCommand.ExecuteAsync(null);

        viewModel.GoToPageIndex(2);
        viewModel.SetGridPageSize(21);

        viewModel.TotalPages.Should().Be(1);
        viewModel.CurrentPage.Should().Be(1);
        viewModel.SelectedPageIndex.Should().Be(0);
        viewModel.DisplayedParts.Should().HaveCount(20);
    }

    private static Mock<IService_MySQL_Dunnage> CreateDunnageServiceWithParts(int partCount)
    {
        var parts = Enumerable
            .Range(1, partCount)
            .Select(index => new Model_DunnagePart
            {
                PartId = $"PART-{index:D3}",
                DunnageTypeName = "Bags",
                ImagePath = $"Images/part{index:D3}.png",
            })
            .ToList();

        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(parts));
        return dunnageService;
    }

    private static ViewModel_Dunnage_ImagePartSearchDialog CreateViewModel(
        Mock<IService_MySQL_Dunnage>? dunnageService = null,
        Mock<IService_DunnageWorkflow>? workflow = null,
        Model_DunnageSession? workflowSession = null,
        Mock<IService_DunnageSettings>? dunnageSettings = null,
        Mock<IService_UserSessionManager>? sessionManager = null
    )
    {
        if (dunnageService is null)
        {
            dunnageService = new Mock<IService_MySQL_Dunnage>();
            dunnageService
                .Setup(service => service.GetAllPartsAsync())
                .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_DunnagePart>()));
            dunnageService
                .Setup(service => service.GetAllInventoriedPartsAsync())
                .ReturnsAsync(
                    Model_Dao_Result_Factory.Success(new List<Model_InventoriedDunnage>())
                );
        }

        workflow ??= new Mock<IService_DunnageWorkflow>();
        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(workflowSession ?? new Model_DunnageSession());

        dunnageSettings ??= new Mock<IService_DunnageSettings>();
        dunnageSettings
            .Setup(service =>
                service.GetBoolAsync(
                    DunnageSettingsKeys.UserPreferences.ShowPartsWithoutImages,
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(false);

        sessionManager ??= new Mock<IService_UserSessionManager>();

        return new ViewModel_Dunnage_ImagePartSearchDialog(
            dunnageService.Object,
            workflow.Object,
            dunnageSettings.Object,
            sessionManager.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }
}
