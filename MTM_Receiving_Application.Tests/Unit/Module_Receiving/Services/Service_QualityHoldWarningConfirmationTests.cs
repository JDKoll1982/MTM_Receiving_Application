using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

/// <summary>
/// FR-034: Manual Entry and Edit Mode share one quality-hold classification and one save-time
/// confirmation, with identical approval wording and theme-safe styling. The initial hold notice
/// stays a separate step from the acknowledgement.
/// </summary>
public sealed class Service_QualityHoldWarningConfirmationTests
{
    private const string RestrictedPartId = "MMFSR0001";
    private const string RestrictedPartType = "Sheet Material - Quality Hold Required";
    private const string UnrestrictedPartId = "MMC000659";

    [Fact]
    public void BuildAcknowledgementText_ShouldUseTheSameWording_WhenTheSameLoadIsConfirmedFromEitherEntryMode()
    {
        var manualEntryLoad = CreateLoad(1, RestrictedPartId);
        manualEntryLoad.QualityHoldRestrictionType = RestrictedPartType;
        var editModeLoad = CreateLoad(1, RestrictedPartId);
        editModeLoad.QualityHoldRestrictionType = RestrictedPartType;

        var manualEntryText = Helper_Receiving_QualityHoldDialog.BuildAcknowledgementText(
            (Model_ReceivingLoad[])[manualEntryLoad]
        );
        var editModeText = Helper_Receiving_QualityHoldDialog.BuildAcknowledgementText(
            (Model_ReceivingLoad[])[editModeLoad]
        );

        manualEntryText.Should().Be(editModeText, "both entry modes show the one acknowledgement");
        manualEntryText.Should().Contain(RestrictedPartId);
        manualEntryText.Should().Contain(RestrictedPartType);
        manualEntryText.Should().Contain("Quality has inspected and accepted");
    }

    [Fact]
    public void BuildHoldNoticeText_ShouldStaySeparateFromTheAcknowledgement_WhenTheSamePartRequiresAHold()
    {
        var load = CreateLoad(1, RestrictedPartId);

        var noticeText = Helper_Receiving_QualityHoldDialog.BuildHoldNoticeText(
            RestrictedPartId,
            RestrictedPartType
        );
        var acknowledgementText = Helper_Receiving_QualityHoldDialog.BuildAcknowledgementText(
            (Model_ReceivingLoad[])[load]
        );

        noticeText.Should().NotBe(acknowledgementText);
        noticeText.Should().Contain("requires a quality hold");
        noticeText.Should().Contain("Contact Quality now");
        noticeText
            .Should()
            .NotContain("Quality has inspected and accepted", "the notice is not the acknowledgement");
        acknowledgementText
            .Should()
            .NotContain("Contact Quality now", "the acknowledgement is not the initial notice");
    }

    [Fact]
    public void DialogWording_ShouldNameDifferentTitlesAndButtons_WhenTheNoticeAndAcknowledgementAreCompared()
    {
        Helper_Receiving_QualityHoldDialog
            .AcknowledgementTitle.Should()
            .NotBe(Helper_Receiving_QualityHoldDialog.HoldNoticeTitle);
        Helper_Receiving_QualityHoldDialog
            .AcknowledgementApprovalText.Should()
            .NotBe(Helper_Receiving_QualityHoldDialog.HoldNoticeApprovalText);
        Helper_Receiving_QualityHoldDialog
            .AcknowledgementCancelText.Should()
            .NotBe(Helper_Receiving_QualityHoldDialog.HoldNoticeCancelText);
    }

    [Fact]
    public void QualityHoldDialog_ShouldBuildBothPromptsFromOneThemedDialog_WhenEitherPromptIsShown()
    {
        var source = ReadQualityHoldDialogSource();

        Regex
            .Matches(source, @"new ContentDialog")
            .Count.Should()
            .Be(1, "Manual Entry and Edit Mode share one dialog construction");
        Regex
            .Matches(source, @"return BuildDialog\(")
            .Count.Should()
            .Be(2, "the hold notice and the acknowledgement both come from the one factory");
        source.Should().Contain("Helper_UI_ContentDialogTheme.ApplyTheme(dialog, xamlRoot)");
        source
            .Should()
            .Contain("DefaultButton = ContentDialogButton.Close", "Cancel is the safe choice");
    }

    [Fact]
    public void QualityHoldDialog_ShouldUseNoLiteralColourOrFontSize_WhenEitherPromptIsBuilt()
    {
        var source = ReadQualityHoldDialogSource();

        Regex
            .IsMatch(source, @"""#[0-9A-Fa-f]{6,8}""")
            .Should()
            .BeFalse("the dialog inherits its colours from the host theme");
        Regex
            .IsMatch(source, @"FontSize\s*=")
            .Should()
            .BeFalse("the dialog inherits its text size from the host theme");
    }

    [Fact]
    public void GetRestrictionType_ShouldReturnTheMockCatalogRestriction_WhenMockDataIsEnabled()
    {
        var service = CreateService(
            catalogFactory: () =>
                new Model_InforVisualMockDataCatalog
                {
                    Parts =
                    [
                        new Model_InforVisualPart
                        {
                            PartID = "MMFQH0001",
                            RequiresQualityHold = true,
                            QualityHoldRestrictionType = "Sheet Material - Quality Hold Required",
                        },
                        new Model_InforVisualPart
                        {
                            PartID = "MMF0005007",
                            RequiresQualityHold = false,
                        },
                    ],
                    PurchaseOrders = new List<Model_InforVisualPO>(),
                }
        );

        service.GetRestrictionType("MMFQH0001").Should().Be("Sheet Material - Quality Hold Required");
        service.IsRestrictedPart("MMFQH0001").Should().BeTrue();
        service.GetRestrictionType("MMF0005007").Should().BeEmpty();
        service.IsRestrictedPart("MMF0005007").Should().BeFalse();
    }

    [Fact]
    public void GetRestrictionType_ShouldResolveTheSameClassification_WhenTheClassificationSourceIsUnavailable()
    {
        var service = CreateService(
            catalogFactory: () => throw new InvalidOperationException("mock catalog unavailable")
        );

        service.GetRestrictionType(RestrictedPartId).Should().Be(RestrictedPartType);
        service.IsRestrictedPart(RestrictedPartId).Should().BeTrue();
        service.GetRestrictionType(UnrestrictedPartId).Should().BeEmpty();
        service.IsRestrictedPart(UnrestrictedPartId).Should().BeFalse();
    }

    [Fact]
    public async Task CheckAndWarnAsync_ShouldNotAcknowledgeTheHold_WhenTheRestrictedPartIsChecked()
    {
        var service = CreateService();
        var load = CreateLoad(1, RestrictedPartId);

        var result = await service.CheckAndWarnAsync(RestrictedPartId, load);

        result.Should().BeTrue();
        load.IsQualityHoldRequired.Should().BeTrue();
        load.QualityHoldRestrictionType.Should().Be(RestrictedPartType);
        load.IsQualityHoldAcknowledged
            .Should()
            .BeFalse("the initial notice never stands in for the save-time acknowledgement");
    }

    [Fact]
    public async Task CheckAndWarnAsync_ShouldClearTheHoldState_WhenThePartIsUnrestricted()
    {
        var service = CreateService();
        var load = CreateLoad(1, UnrestrictedPartId);
        load.IsQualityHoldRequired = true;
        load.IsQualityHoldAcknowledged = true;
        load.QualityHoldRestrictionType = RestrictedPartType;

        var result = await service.CheckAndWarnAsync(UnrestrictedPartId, load);

        result.Should().BeTrue();
        load.IsQualityHoldRequired.Should().BeFalse();
        load.IsQualityHoldAcknowledged.Should().BeFalse();
        load.QualityHoldRestrictionType.Should().BeEmpty();
    }

    [Fact]
    public async Task ConfirmBeforeSaveAsync_ShouldAllowTheSave_WhenNoLoadRequiresAcknowledgement()
    {
        var service = CreateService();

        var confirmed = await service.ConfirmBeforeSaveAsync(
            Array.Empty<Model_ReceivingLoad>()
        );

        confirmed.Should().BeTrue();
    }

    [Fact]
    public async Task ConfirmBeforeSaveAsync_ShouldRefuseTheSave_WhenNoDialogHostIsAvailable()
    {
        var service = CreateService();
        var load = CreateLoad(1, RestrictedPartId);
        load.IsQualityHoldRequired = true;

        var confirmed = await service.ConfirmBeforeSaveAsync((Model_ReceivingLoad[])[load]);

        confirmed.Should().BeFalse("a save is never allowed through without the acknowledgement");
        load.IsQualityHoldAcknowledged.Should().BeFalse();
    }

    [Fact]
    public async Task SaveAsync_ShouldUseTheOneSharedConfirmation_WhenManualEntryAndEditModeSaveARestrictedLoad()
    {
        var manualEntryLoad = CreateLoad(1, RestrictedPartId);
        manualEntryLoad.IsNonPOItem = true;
        var editModeLoad = CreateLoad(1, RestrictedPartId);

        var qualityHold = new Mock<IService_QualityHoldWarning>();
        qualityHold
            .Setup(service => service.GetRestrictionType(RestrictedPartId))
            .Returns(RestrictedPartType);
        qualityHold
            .Setup(service =>
                service.ConfirmBeforeSaveAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(false);

        var workflow = CreateWorkflowMock(manualEntryLoad);
        var manualEntry = CreateManualEntryViewModel(workflow, qualityHold.Object);
        var mysql = TestSupport_EditModeViewModelFactory.CreateEditBatchService();
        var editMode = await TestSupport_EditModeViewModelFactory.CreateAsync(
            (Model_ReceivingLoad[])[editModeLoad],
            mysqlService: mysql.Object,
            qualityHoldWarning: qualityHold.Object
        );

        await manualEntry.SaveCommand.ExecuteAsync(null);
        await editMode.SaveCommand.ExecuteAsync(null);

        qualityHold.Verify(
            service => service.ConfirmBeforeSaveAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()),
            Times.Exactly(2)
        );
        workflow.Verify(service => service.AdvanceToNextStepAsync(), Times.Never);
        mysql.Verify(
            service =>
                service.ApplyEditBatchAsync(
                    It.IsAny<Enum_DataSourceType>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>(),
                    It.IsAny<IReadOnlyDictionary<string, IReadOnlyList<string>>>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()
                ),
            Times.Never
        );
        editMode.StatusMessage.Should().Be("Save cancelled. Nothing was changed.");
        manualEntryLoad.IsQualityHoldRequired.Should().BeTrue();
        manualEntryLoad.IsQualityHoldAcknowledged.Should().BeFalse();
        editModeLoad.IsQualityHoldRequired.Should().BeTrue();
        editModeLoad.IsQualityHoldAcknowledged.Should().BeFalse();
    }

    [Fact]
    public async Task SaveAsync_ShouldNotAskForQualityHoldConfirmation_WhenManualEntryAndEditModeSaveAnUnrestrictedLoad()
    {
        var manualEntryLoad = CreateLoad(1, UnrestrictedPartId);
        manualEntryLoad.IsNonPOItem = true;
        var editModeLoad = CreateLoad(1, UnrestrictedPartId);

        var qualityHold = new Mock<IService_QualityHoldWarning>();
        qualityHold
            .Setup(service => service.GetRestrictionType(UnrestrictedPartId))
            .Returns(string.Empty);

        var workflow = CreateWorkflowMock(manualEntryLoad);
        var manualEntry = CreateManualEntryViewModel(workflow, qualityHold.Object);
        var editMode = await TestSupport_EditModeViewModelFactory.CreateAsync(
            (Model_ReceivingLoad[])[editModeLoad],
            qualityHoldWarning: qualityHold.Object
        );

        await manualEntry.SaveCommand.ExecuteAsync(null);
        await editMode.SaveCommand.ExecuteAsync(null);

        qualityHold.Verify(
            service => service.ConfirmBeforeSaveAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()),
            Times.Never
        );
        manualEntryLoad.IsQualityHoldRequired.Should().BeFalse();
        editModeLoad.IsQualityHoldRequired.Should().BeFalse();
        workflow.Verify(service => service.AdvanceToNextStepAsync(), Times.Once);
    }

    [Fact]
    public async Task SaveAsync_ShouldHandleAnUnavailableRestrictionCheckTheSameWay_WhenBothEntryModesSaveARestrictedLoad()
    {
        var service = CreateService(
            catalogFactory: () => throw new InvalidOperationException("mock catalog unavailable")
        );
        var manualEntryLoad = CreateLoad(1, RestrictedPartId);
        manualEntryLoad.IsNonPOItem = true;
        var editModeLoad = CreateLoad(1, RestrictedPartId);

        var workflow = CreateWorkflowMock(manualEntryLoad);
        var manualEntry = CreateManualEntryViewModel(workflow, service);
        var mysql = TestSupport_EditModeViewModelFactory.CreateEditBatchService();
        var editMode = await TestSupport_EditModeViewModelFactory.CreateAsync(
            (Model_ReceivingLoad[])[editModeLoad],
            mysqlService: mysql.Object,
            qualityHoldWarning: service
        );

        await manualEntry.SaveCommand.ExecuteAsync(null);
        await editMode.SaveCommand.ExecuteAsync(null);

        manualEntryLoad.IsQualityHoldRequired.Should().BeTrue();
        manualEntryLoad.QualityHoldRestrictionType.Should().Be(RestrictedPartType);
        editModeLoad.IsQualityHoldRequired.Should().BeTrue();
        editModeLoad.QualityHoldRestrictionType.Should().Be(RestrictedPartType);
        workflow.Verify(service => service.AdvanceToNextStepAsync(), Times.Never);
        mysql.Verify(
            service =>
                service.ApplyEditBatchAsync(
                    It.IsAny<Enum_DataSourceType>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>(),
                    It.IsAny<IReadOnlyDictionary<string, IReadOnlyList<string>>>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()
                ),
            Times.Never
        );
        editMode.StatusMessage.Should().Be("Save cancelled. Nothing was changed.");
    }

    private static Service_QualityHoldWarning CreateService(
        Func<Model_InforVisualMockDataCatalog>? catalogFactory = null
    )
    {
        var appSettings = new Mock<IService_AppSettings>();
        appSettings
            .Setup(service => service.GetUseInforVisualMockData())
            .Returns(catalogFactory is not null);

        var mockDataCatalog = new Mock<IService_InforVisualMockDataCatalog>();
        if (catalogFactory is not null)
        {
            mockDataCatalog.Setup(service => service.GetCatalog()).Returns(catalogFactory);
        }

        return new Service_QualityHoldWarning(
            appSettings.Object,
            mockDataCatalog.Object,
            new Mock<IService_Window>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_ReceivingSettings>().Object
        );
    }

    private static Model_ReceivingLoad CreateLoad(int loadNumber, string partId)
    {
        return new Model_ReceivingLoad
        {
            LoadNumber = loadNumber,
            PartID = partId,
            WeightQuantity = 1000m,
            HeatLotNumber = "LOT-1",
            InitialLocation = "V-F0-07",
            PackagesPerLoad = 1,
        };
    }

    private static Mock<IService_ReceivingWorkflow> CreateWorkflowMock(Model_ReceivingLoad load)
    {
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(new Model_ReceivingSession { Loads = [load] });
        workflow
            .Setup(service => service.AdvanceToNextStepAsync())
            .ReturnsAsync(
                Model_ReceivingWorkflowStepResult.SuccessResult(Enum_ReceivingWorkflowStep.Review)
            );

        return workflow;
    }

    private static ViewModel_Receiving_ManualEntry CreateManualEntryViewModel(
        Mock<IService_ReceivingWorkflow> workflow,
        IService_QualityHoldWarning qualityHoldWarning
    )
    {
        var validation = new Mock<IService_ReceivingValidation>();
        validation.SetupGet(service => service.PresetLocations).Returns(Array.Empty<string>());
        validation
            .Setup(service => service.ValidateSessionAsync(It.IsAny<List<Model_ReceivingLoad>>()))
            .ReturnsAsync(Model_ReceivingValidationResult.Success());
        validation
            .Setup(service =>
                service.ValidateLocationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<bool>()
                )
            )
            .ReturnsAsync(Model_ReceivingValidationResult.Success());

        var settings = new Mock<IService_ReceivingSettings>();
        settings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);

        var errorHandler = new Mock<IService_ErrorHandler>();
        errorHandler
            .Setup(service =>
                service.HandleErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<bool>()
                )
            )
            .Returns(Task.CompletedTask);

        return new ViewModel_Receiving_ManualEntry(
            workflow.Object,
            validation.Object,
            new Mock<IService_InforVisual>().Object,
            qualityHoldWarning,
            errorHandler.Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Window>().Object,
            new Mock<IService_Help>().Object,
            settings.Object,
            new Mock<IService_ViewModelRegistry>().Object,
            new Mock<IService_Notification>().Object
        );
    }

    private static string ReadQualityHoldDialogSource()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "Module_Receiving",
                "Helpers",
                "Helper_Receiving_QualityHoldDialog.cs"
            );

            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"Could not find Helper_Receiving_QualityHoldDialog.cs walking up from {AppContext.BaseDirectory}"
        );
    }
}
