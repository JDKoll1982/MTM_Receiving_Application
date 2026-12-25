using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

public sealed class Service_ReceivingWorkflowMockDataTests
{
    [Fact]
    public async Task SaveToDatabaseOnlyAsync_ShouldAppendMockReceivingTransactions_WhenMockDataIsEnabled()
    {
        var sessionManagerMock = new Mock<IService_SessionManager>();
        var receivingLabelDataMock = new Mock<IService_ReceivingLabelData>();
        var mySqlReceivingMock = new Mock<IService_MySQL_Receiving>();
        var validationMock = new Mock<IService_ReceivingValidation>();
        var qualityHoldWarningMock = new Mock<IService_QualityHoldWarning>();
        var receivingSettingsMock = new Mock<IService_ReceivingSettings>();
        var appSettingsMock = new Mock<IService_AppSettings>();
        var mockCatalog = new Mock<IService_InforVisualMockDataCatalog>();
        var viewModelRegistryMock = new Mock<IService_ViewModelRegistry>();
        var userSessionManagerMock = new Mock<IService_UserSessionManager>();

        validationMock
            .Setup(service => service.ValidateSessionAsync(It.IsAny<List<Model_ReceivingLoad>>()))
            .ReturnsAsync(Model_ReceivingValidationResult.Success());
        receivingSettingsMock
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);
        appSettingsMock.Setup(service => service.GetUseInforVisualMockData()).Returns(true);
        qualityHoldWarningMock
            .Setup(service =>
                service.ConfirmBeforeSaveAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(true);
        mySqlReceivingMock
            .Setup(service =>
                service.SaveReceivingLoadsAsync(It.IsAny<List<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(
                new Model_ReceivingReceiptSaveResult
                {
                    InsertedLoadIds = new List<Guid> { Guid.NewGuid() },
                }
            );
        mockCatalog
            .Setup(service => service.GetCatalog())
            .Returns(
                new Model_InforVisualMockDataCatalog
                {
                    Locations = new List<string> { "W-K0-10", "W-K0-11", "W-K0-12" },
                    PurchaseOrders =
                    [
                        new Model_InforVisualPO
                        {
                            PONumber = "PO-054562B",
                            Parts =
                            [
                                new Model_InforVisualPart
                                {
                                    PartID = "FHS-0420-20",
                                    POLineNumber = "1",
                                    DefaultLocationId = "W-K0-09",
                                },
                            ],
                        },
                    ],
                }
            );
        mockCatalog
            .Setup(service =>
                service.AppendReceivingTransactionsAsync(
                    It.IsAny<IEnumerable<Model_InforVisualMockReceivingTransaction>>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(1, 1));
        sessionManagerMock.Setup(service => service.SessionExists()).Returns(false);

        var service = new Service_ReceivingWorkflow(
            sessionManagerMock.Object,
            receivingLabelDataMock.Object,
            mySqlReceivingMock.Object,
            validationMock.Object,
            qualityHoldWarningMock.Object,
            receivingSettingsMock.Object,
            appSettingsMock.Object,
            mockCatalog.Object,
            new Mock<IService_LoggingUtility>().Object,
            viewModelRegistryMock.Object,
            userSessionManagerMock.Object,
            new Mock<IService_UserPrivileges>().Object,
            new Mock<IService_UserPreferences>().Object
        );

        await service.StartWorkflowAsync();
        service.CurrentSession.Loads.Add(
            new Model_ReceivingLoad
            {
                LoadID = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                PoNumber = "54562B",
                PartID = "FHS-0420-20",
                PoLineNumber = "1",
                InitialLocation = "W-K0-07",
                WeightQuantity = 120,
                UnitOfMeasure = "EA",
                ReceivedDate = new DateTime(2026, 4, 5, 9, 30, 0),
            }
        );

        var result = await service.SaveToDatabaseOnlyAsync();

        result.Success.Should().BeTrue();
        mockCatalog.Verify(
            service =>
                service.AppendReceivingTransactionsAsync(
                    It.Is<IEnumerable<Model_InforVisualMockReceivingTransaction>>(transactions =>
                        transactions.Count() == 1
                        && transactions.First().PONumber == "PO-054562B"
                        && transactions.First().CurrentLocationId == "W-K0-09"
                        && transactions.First().ReceiptLocationId == "W-K0-07"
                    )
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task SaveToDatabaseOnlyAsync_ShouldCreateDistinctMockDestinationLocations_WhenMultipleLoadsAreSaved()
    {
        var sessionManagerMock = new Mock<IService_SessionManager>();
        var receivingLabelDataMock = new Mock<IService_ReceivingLabelData>();
        var mySqlReceivingMock = new Mock<IService_MySQL_Receiving>();
        var validationMock = new Mock<IService_ReceivingValidation>();
        var qualityHoldWarningMock = new Mock<IService_QualityHoldWarning>();
        var receivingSettingsMock = new Mock<IService_ReceivingSettings>();
        var appSettingsMock = new Mock<IService_AppSettings>();
        var mockCatalog = new Mock<IService_InforVisualMockDataCatalog>();
        var viewModelRegistryMock = new Mock<IService_ViewModelRegistry>();
        var userSessionManagerMock = new Mock<IService_UserSessionManager>();

        validationMock
            .Setup(service => service.ValidateSessionAsync(It.IsAny<List<Model_ReceivingLoad>>()))
            .ReturnsAsync(Model_ReceivingValidationResult.Success());
        receivingSettingsMock
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);
        appSettingsMock.Setup(service => service.GetUseInforVisualMockData()).Returns(true);
        qualityHoldWarningMock
            .Setup(service =>
                service.ConfirmBeforeSaveAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(true);
        mySqlReceivingMock
            .Setup(service =>
                service.SaveReceivingLoadsAsync(It.IsAny<List<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(
                new Model_ReceivingReceiptSaveResult
                {
                    InsertedLoadIds = new List<Guid> { Guid.NewGuid(), Guid.NewGuid() },
                }
            );
        mockCatalog.Setup(service => service.GetLocations()).Returns((string[])["W-K0-10", "W-K0-11"]);
        mockCatalog
            .Setup(service => service.GetCatalog())
            .Returns(
                new Model_InforVisualMockDataCatalog
                {
                    Locations = new List<string> { "W-K0-10", "W-K0-11" },
                    PurchaseOrders =
                    [
                        new Model_InforVisualPO
                        {
                            PONumber = "PO-054562B",
                            Parts =
                            [
                                new Model_InforVisualPart
                                {
                                    PartID = "FHS-0420-20",
                                    POLineNumber = "1",
                                    DefaultLocationId = "W-K0-09",
                                },
                            ],
                        },
                    ],
                }
            );
        mockCatalog
            .Setup(service =>
                service.AppendReceivingTransactionsAsync(
                    It.IsAny<IEnumerable<Model_InforVisualMockReceivingTransaction>>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(2, 2));
        sessionManagerMock.Setup(service => service.SessionExists()).Returns(false);

        var service = new Service_ReceivingWorkflow(
            sessionManagerMock.Object,
            receivingLabelDataMock.Object,
            mySqlReceivingMock.Object,
            validationMock.Object,
            qualityHoldWarningMock.Object,
            receivingSettingsMock.Object,
            appSettingsMock.Object,
            mockCatalog.Object,
            new Mock<IService_LoggingUtility>().Object,
            viewModelRegistryMock.Object,
            userSessionManagerMock.Object,
            new Mock<IService_UserPrivileges>().Object,
            new Mock<IService_UserPreferences>().Object
        );

        await service.StartWorkflowAsync();
        service.CurrentSession.Loads.AddRange((Model_ReceivingLoad[])[
            new Model_ReceivingLoad
            {
                LoadID = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                PoNumber = "54562B",
                PartID = "FHS-0420-20",
                PoLineNumber = "1",
                InitialLocation = "W-K0-07",
                WeightQuantity = 120,
                UnitOfMeasure = "EA",
                LoadNumber = 1,
                ReceivedDate = new DateTime(2026, 4, 5, 9, 30, 0),
            },
            new Model_ReceivingLoad
            {
                LoadID = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                PoNumber = "54562B",
                PartID = "FHS-0420-20",
                PoLineNumber = "1",
                InitialLocation = "W-K0-07",
                WeightQuantity = 95,
                UnitOfMeasure = "EA",
                LoadNumber = 2,
                ReceivedDate = new DateTime(2026, 4, 5, 9, 30, 0),
            },
        ]);

        var result = await service.SaveToDatabaseOnlyAsync();

        result.Success.Should().BeTrue();
        mockCatalog.Verify(
            catalog =>
                catalog.AppendReceivingTransactionsAsync(
                    It.Is<IEnumerable<Model_InforVisualMockReceivingTransaction>>(transactions =>
                        transactions.Count() == 2
                        && transactions
                            .Select(transaction => transaction.Quantity)
                            .OrderBy(quantity => quantity)
                            .SequenceEqual(new[] { 95m, 120m })
                        && transactions
                            .Select(transaction => transaction.CurrentLocationId)
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .Count() == 2
                    )
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task AdvanceToNextStepAsync_ShouldMarkGeneratedLoadsAsQualityHold_WhenCurrentPartRequiresIt()
    {
        var sessionManagerMock = new Mock<IService_SessionManager>();
        var receivingLabelDataMock = new Mock<IService_ReceivingLabelData>();
        var mySqlReceivingMock = new Mock<IService_MySQL_Receiving>();
        var validationMock = new Mock<IService_ReceivingValidation>();
        var qualityHoldWarningMock = new Mock<IService_QualityHoldWarning>();
        var receivingSettingsMock = new Mock<IService_ReceivingSettings>();
        var appSettingsMock = new Mock<IService_AppSettings>();
        var mockCatalog = new Mock<IService_InforVisualMockDataCatalog>();
        var viewModelRegistryMock = new Mock<IService_ViewModelRegistry>();
        var userSessionManagerMock = new Mock<IService_UserSessionManager>();

        validationMock
            .Setup(service =>
                service.ValidateLocationAsync(It.IsAny<string?>(), It.IsAny<string>())
            )
            .ReturnsAsync(Model_ReceivingValidationResult.Success());
        receivingSettingsMock
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);
        appSettingsMock.Setup(service => service.GetUseInforVisualMockData()).Returns(true);
        qualityHoldWarningMock
            .Setup(service =>
                service.ConfirmBeforeSaveAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(true);
        sessionManagerMock.Setup(service => service.SessionExists()).Returns(false);

        var service = new Service_ReceivingWorkflow(
            sessionManagerMock.Object,
            receivingLabelDataMock.Object,
            mySqlReceivingMock.Object,
            validationMock.Object,
            qualityHoldWarningMock.Object,
            receivingSettingsMock.Object,
            appSettingsMock.Object,
            mockCatalog.Object,
            new Mock<IService_LoggingUtility>().Object,
            viewModelRegistryMock.Object,
            userSessionManagerMock.Object,
            new Mock<IService_UserPrivileges>().Object,
            new Mock<IService_UserPreferences>().Object
        );

        await service.StartWorkflowAsync();
        service.CurrentPONumber = "PO-033349";
        service.CurrentPart = new Model_InforVisualPart
        {
            PartID = "MMFQH0001",
            POLineNumber = "2",
            Description = "Mock quality hold sheet for receiving workflow validation",
            UnitOfMeasure = "EA",
            QtyOrdered = 240,
            RemainingQuantity = 48,
            DefaultLocationId = "QUALITY",
            RequiresQualityHold = true,
            QualityHoldRestrictionType = "Sheet Material - Quality Hold Required",
        };
        service.NumberOfLoads = 2;
        service.GoToStep(Enum_ReceivingWorkflowStep.LoadEntry);

        var result = await service.AdvanceToNextStepAsync();

        result.Success.Should().BeTrue();
        service.CurrentSession.Loads.Should().HaveCount(2);
        service
            .CurrentSession.Loads.Should()
            .OnlyContain(load =>
                load.IsQualityHoldRequired
                && !load.IsQualityHoldAcknowledged
                && load.QualityHoldRestrictionType == "Sheet Material - Quality Hold Required"
                && load.PartID == "MMFQH0001"
            );
    }

    [Fact]
    public async Task SaveSessionAsync_ShouldRequestFinalQualityHoldConfirmation_BeforeSavingLabelQueue()
    {
        var sessionManagerMock = new Mock<IService_SessionManager>();
        var receivingLabelDataMock = new Mock<IService_ReceivingLabelData>();
        var mySqlReceivingMock = new Mock<IService_MySQL_Receiving>();
        var validationMock = new Mock<IService_ReceivingValidation>();
        var qualityHoldWarningMock = new Mock<IService_QualityHoldWarning>();
        var receivingSettingsMock = new Mock<IService_ReceivingSettings>();
        var appSettingsMock = new Mock<IService_AppSettings>();
        var mockCatalog = new Mock<IService_InforVisualMockDataCatalog>();
        var viewModelRegistryMock = new Mock<IService_ViewModelRegistry>();
        var userSessionManagerMock = new Mock<IService_UserSessionManager>();

        validationMock
            .Setup(service => service.ValidateSessionAsync(It.IsAny<List<Model_ReceivingLoad>>()))
            .ReturnsAsync(Model_ReceivingValidationResult.Success());
        qualityHoldWarningMock
            .Setup(service =>
                service.ConfirmBeforeSaveAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(true);
        mySqlReceivingMock
            .Setup(service =>
                service.SaveReceivingLoadsAsync(It.IsAny<List<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(
                new Model_ReceivingReceiptSaveResult
                {
                    InsertedLoadIds = new List<Guid> { Guid.NewGuid() },
                }
            );
        sessionManagerMock.Setup(service => service.ClearSessionAsync()).ReturnsAsync(true);

        var service = new Service_ReceivingWorkflow(
            sessionManagerMock.Object,
            receivingLabelDataMock.Object,
            mySqlReceivingMock.Object,
            validationMock.Object,
            qualityHoldWarningMock.Object,
            receivingSettingsMock.Object,
            appSettingsMock.Object,
            mockCatalog.Object,
            new Mock<IService_LoggingUtility>().Object,
            viewModelRegistryMock.Object,
            userSessionManagerMock.Object,
            new Mock<IService_UserPrivileges>().Object,
            new Mock<IService_UserPreferences>().Object
        );

        service.CurrentSession.Loads.Add(
            new Model_ReceivingLoad
            {
                PartID = "MMFQH0001",
                PoNumber = "PO-033349",
                PoLineNumber = "2",
                LoadNumber = 1,
                WeightQuantity = 120,
                IsQualityHoldRequired = true,
                IsQualityHoldAcknowledged = false,
                QualityHoldRestrictionType = "Sheet Material - Quality Hold Required",
            }
        );

        var result = await service.SaveSessionAsync();

        result.Success.Should().BeTrue();
        service.CurrentSession.Loads.Should().BeEmpty();
        qualityHoldWarningMock.Verify(
            warning =>
                warning.ConfirmBeforeSaveAsync(
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(loads =>
                        loads.Count == 1
                        && loads[0].PartID == "MMFQH0001"
                        && loads[0].IsQualityHoldRequired
                    )
                ),
            Times.Once
        );
        mySqlReceivingMock.Verify(
            service =>
                service.SaveReceivingLoadsAsync(
                    It.Is<List<Model_ReceivingLoad>>(loads =>
                        loads.Count == 1 && loads[0].IsQualityHoldAcknowledged
                    )
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task SaveSessionAsync_ShouldCancelBeforeQueueSave_WhenFinalQualityHoldConfirmationIsDeclined()
    {
        var sessionManagerMock = new Mock<IService_SessionManager>();
        var receivingLabelDataMock = new Mock<IService_ReceivingLabelData>();
        var mySqlReceivingMock = new Mock<IService_MySQL_Receiving>();
        var validationMock = new Mock<IService_ReceivingValidation>();
        var qualityHoldWarningMock = new Mock<IService_QualityHoldWarning>();
        var receivingSettingsMock = new Mock<IService_ReceivingSettings>();
        var appSettingsMock = new Mock<IService_AppSettings>();
        var mockCatalog = new Mock<IService_InforVisualMockDataCatalog>();
        var viewModelRegistryMock = new Mock<IService_ViewModelRegistry>();
        var userSessionManagerMock = new Mock<IService_UserSessionManager>();

        validationMock
            .Setup(service => service.ValidateSessionAsync(It.IsAny<List<Model_ReceivingLoad>>()))
            .ReturnsAsync(Model_ReceivingValidationResult.Success());
        qualityHoldWarningMock
            .Setup(service =>
                service.ConfirmBeforeSaveAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(false);

        var service = new Service_ReceivingWorkflow(
            sessionManagerMock.Object,
            receivingLabelDataMock.Object,
            mySqlReceivingMock.Object,
            validationMock.Object,
            qualityHoldWarningMock.Object,
            receivingSettingsMock.Object,
            appSettingsMock.Object,
            mockCatalog.Object,
            new Mock<IService_LoggingUtility>().Object,
            viewModelRegistryMock.Object,
            userSessionManagerMock.Object,
            new Mock<IService_UserPrivileges>().Object,
            new Mock<IService_UserPreferences>().Object
        );

        service.CurrentSession.Loads.Add(
            new Model_ReceivingLoad
            {
                PartID = "MMFQH0001",
                PoNumber = "PO-033349",
                PoLineNumber = "2",
                LoadNumber = 1,
                WeightQuantity = 120,
                IsQualityHoldRequired = true,
                IsQualityHoldAcknowledged = false,
                QualityHoldRestrictionType = "Sheet Material - Quality Hold Required",
            }
        );

        var result = await service.SaveSessionAsync();

        result.Success.Should().BeFalse();
        result
            .Errors.Should()
            .ContainSingle(error =>
                error.Contains(
                    "Quality hold acknowledgment required before saving",
                    StringComparison.Ordinal
                )
            );
        service.CurrentSession.Loads.Should().HaveCount(1);
        service.CurrentSession.Loads[0].IsQualityHoldAcknowledged.Should().BeFalse();
        mySqlReceivingMock.Verify(
            receiving => receiving.SaveReceivingLoadsAsync(It.IsAny<List<Model_ReceivingLoad>>()),
            Times.Never
        );
        sessionManagerMock.Verify(manager => manager.ClearSessionAsync(), Times.Never);
    }

    [Fact]
    public async Task AdvanceToNextStepAsync_ShouldPreserveNonPoReference_WhenGuidedLoadsAreGenerated()
    {
        var sessionManagerMock = new Mock<IService_SessionManager>();
        var receivingLabelDataMock = new Mock<IService_ReceivingLabelData>();
        var mySqlReceivingMock = new Mock<IService_MySQL_Receiving>();
        var validationMock = new Mock<IService_ReceivingValidation>();
        var qualityHoldWarningMock = new Mock<IService_QualityHoldWarning>();
        var receivingSettingsMock = new Mock<IService_ReceivingSettings>();
        var appSettingsMock = new Mock<IService_AppSettings>();
        var mockCatalog = new Mock<IService_InforVisualMockDataCatalog>();
        var viewModelRegistryMock = new Mock<IService_ViewModelRegistry>();
        var userSessionManagerMock = new Mock<IService_UserSessionManager>();

        receivingSettingsMock
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);
        validationMock
            .Setup(service =>
                service.ValidateLocationAsync(It.IsAny<string?>(), It.IsAny<string>())
            )
            .ReturnsAsync(Model_ReceivingValidationResult.Success());
        appSettingsMock.Setup(service => service.GetUseInforVisualMockData()).Returns(false);
        sessionManagerMock.Setup(service => service.SessionExists()).Returns(false);

        var service = new Service_ReceivingWorkflow(
            sessionManagerMock.Object,
            receivingLabelDataMock.Object,
            mySqlReceivingMock.Object,
            validationMock.Object,
            qualityHoldWarningMock.Object,
            receivingSettingsMock.Object,
            appSettingsMock.Object,
            mockCatalog.Object,
            new Mock<IService_LoggingUtility>().Object,
            viewModelRegistryMock.Object,
            userSessionManagerMock.Object,
            new Mock<IService_UserPrivileges>().Object,
            new Mock<IService_UserPreferences>().Object
        );

        await service.StartWorkflowAsync();
        service.IsNonPOItem = true;
        service.CurrentPONumber = "Stock Replenishment";
        service.CurrentPart = new Model_InforVisualPart
        {
            PartID = "MMFTEST001",
            POLineNumber = string.Empty,
            Description = "Non-PO receiving test part",
            UnitOfMeasure = "EA",
        };
        service.NumberOfLoads = 2;
        service.CurrentLocation = "RECV";
        service.GoToStep(Enum_ReceivingWorkflowStep.POEntry);

        var poStepResult = await service.AdvanceToNextStepAsync();
        var loadStepResult = await service.AdvanceToNextStepAsync();

        poStepResult.Success.Should().BeTrue();
        loadStepResult.Success.Should().BeTrue();
        service.CurrentSession.IsNonPO.Should().BeTrue();
        service.CurrentSession.PoNumber.Should().Be("Stock Replenishment");
        service.CurrentSession.Loads.Should().HaveCount(2);
        service
            .CurrentSession.Loads.Should()
            .OnlyContain(load => load.IsNonPOItem && load.PoNumber == "Stock Replenishment");
    }

    [Fact]
    public async Task AdvanceToNextStepAsync_ShouldAskForThePart_WhenThePoHasNoPartChosenYet()
    {
        var service = CreateWorkflowServiceForStepTests();
        await service.StartWorkflowAsync();
        service.IsNonPOItem = false;
        service.CurrentPONumber = "PO-066868";
        service.IsPoPartListLoaded = true;
        service.CurrentPart = null;
        service.GoToStep(Enum_ReceivingWorkflowStep.POEntry);

        var poStepResult = await service.AdvanceToNextStepAsync();

        poStepResult.Success.Should().BeTrue();
        service
            .CurrentStep.Should()
            .Be(
                Enum_ReceivingWorkflowStep.PartSelection,
                "the part belongs on its own page now, not on the PO page"
            );

        var withoutPart = await service.AdvanceToNextStepAsync();

        withoutPart.Success.Should().BeFalse();
        withoutPart.ValidationErrors.Should().Contain("Choose the part you are receiving.");
        service.CurrentStep.Should().Be(Enum_ReceivingWorkflowStep.PartSelection);

        service.CurrentPart = new Model_InforVisualPart
        {
            PartID = "MMFTEST002",
            POLineNumber = "1",
            Description = "Part step test part",
            UnitOfMeasure = "EA",
        };

        var withPart = await service.AdvanceToNextStepAsync();

        withPart.Success.Should().BeTrue();
        service.CurrentStep.Should().Be(Enum_ReceivingWorkflowStep.LoadEntry);
    }

    [Fact]
    public async Task GoToPreviousStep_ShouldReturnToThePartStep_WhenThePartWasChosenOnAPo()
    {
        var service = CreateWorkflowServiceForStepTests();
        await service.StartWorkflowAsync();
        service.IsNonPOItem = false;
        service.GoToStep(Enum_ReceivingWorkflowStep.LoadEntry);

        var result = service.GoToPreviousStep();

        result.Success.Should().BeTrue();
        service.CurrentStep.Should().Be(Enum_ReceivingWorkflowStep.PartSelection);
        service.GoToPreviousStep();
        service.CurrentStep.Should().Be(Enum_ReceivingWorkflowStep.POEntry);
    }

    [Fact]
    public async Task GoToPreviousStep_ShouldSkipThePartStep_WhenTheReceiptIsNonPo()
    {
        var service = CreateWorkflowServiceForStepTests();
        await service.StartWorkflowAsync();
        service.IsNonPOItem = true;
        service.GoToStep(Enum_ReceivingWorkflowStep.LoadEntry);

        var result = service.GoToPreviousStep();

        result.Success.Should().BeTrue();
        service
            .CurrentStep.Should()
            .Be(
                Enum_ReceivingWorkflowStep.POEntry,
                "a non-PO receipt types its part on the PO page and never visits the part step"
            );
    }

    [Fact]
    public async Task AdvanceToNextStepAsync_ShouldShowTheReview_WhenTheRowsCameFromManualEntry()
    {
        var service = CreateWorkflowServiceForStepTests();
        await service.StartWorkflowAsync();
        service.GoToStep(Enum_ReceivingWorkflowStep.ManualEntry);

        var result = await service.AdvanceToNextStepAsync();

        result.Success.Should().BeTrue();
        service
            .CurrentStep.Should()
            .Be(
                Enum_ReceivingWorkflowStep.Review,
                "a manual receipt is reviewed before it is written, like every other receipt"
            );
    }

    [Fact]
    public async Task GoToPreviousStep_ShouldReturnToTheGrid_WhenTheReviewCameFromManualEntry()
    {
        var service = CreateWorkflowServiceForStepTests();
        await service.StartWorkflowAsync();
        service.GoToStep(Enum_ReceivingWorkflowStep.ManualEntry);
        await service.AdvanceToNextStepAsync();

        var result = service.GoToPreviousStep();

        result.Success.Should().BeTrue();
        service
            .CurrentStep.Should()
            .Be(
                Enum_ReceivingWorkflowStep.ManualEntry,
                "a manual clerk goes back to the grid they typed into, not into the guided walk"
            );
    }

    [Fact]
    public async Task GoToPreviousStep_ShouldReturnToThePackageStep_WhenTheReviewCameFromTheWalk()
    {
        var service = CreateWorkflowServiceForStepTests();
        await service.StartWorkflowAsync();
        service.GoToStep(Enum_ReceivingWorkflowStep.Review);

        var result = service.GoToPreviousStep();

        result.Success.Should().BeTrue();
        service.CurrentStep.Should().Be(Enum_ReceivingWorkflowStep.PackageTypeEntry);
    }

    private static Service_ReceivingWorkflow CreateWorkflowServiceForStepTests()
    {
        var receivingSettingsMock = new Mock<IService_ReceivingSettings>();
        receivingSettingsMock
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);

        var validationMock = new Mock<IService_ReceivingValidation>();
        validationMock
            .Setup(service =>
                service.ValidateLocationAsync(It.IsAny<string?>(), It.IsAny<string>())
            )
            .ReturnsAsync(Model_ReceivingValidationResult.Success());

        var sessionManagerMock = new Mock<IService_SessionManager>();
        sessionManagerMock.Setup(service => service.SessionExists()).Returns(false);

        var appSettingsMock = new Mock<IService_AppSettings>();
        appSettingsMock.Setup(service => service.GetUseInforVisualMockData()).Returns(false);

        return new Service_ReceivingWorkflow(
            sessionManagerMock.Object,
            new Mock<IService_ReceivingLabelData>().Object,
            new Mock<IService_MySQL_Receiving>().Object,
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
    }
}
