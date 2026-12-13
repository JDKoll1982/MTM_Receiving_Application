using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Enums;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Volvo.Contracts;
using MTM_Receiving_Application.Module_Volvo.Data;
using MTM_Receiving_Application.Module_Volvo.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reprint.Services;

public sealed class Service_ReprintTests
{
    [Fact]
    public async Task ReceivingReprintAsync_ShouldBucketQueuedAlreadyQueuedAndFailed_WhenMixOfOutcomes()
    {
        var receivingService = new Mock<IService_MySQL_Receiving>();
        receivingService
            .Setup(s => s.InsertFromHistoryAsync(1))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(1));
        receivingService
            .Setup(s => s.InsertFromHistoryAsync(2))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<int>(
                    "This history record is already queued for reprint."
                )
            );
        receivingService
            .Setup(s => s.InsertFromHistoryAsync(3))
            .ReturnsAsync(Model_Dao_Result_Factory.Failure<int>("Database unavailable."));

        var service = new Service_Reprint_Receiving(
            receivingService.Object,
            new Mock<IService_LoggingUtility>().Object
        );

        var result = await service.ReprintAsync((string[])["1", "2", "3", "1"]);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.QueuedCount.Should().Be(1);
        result.Data.AlreadyQueuedCount.Should().Be(1);
        result.Data.FailedCount.Should().Be(1);
        result.Data.Queued.Should().Contain("1");
        result.Data.AlreadyQueued.Should().Contain("2");
        result.Data.Failed.Should().Contain("3");
    }

    [Fact]
    public async Task DunnageReprintAsync_ShouldBucketAlreadyQueuedAsDuplicate_WhenDaoReportsAlreadyQueued()
    {
        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(s => s.InsertFromHistoryAsync("load-1"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(1));
        dunnageService
            .Setup(s => s.InsertFromHistoryAsync("load-2"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<int>(
                    "This history record is already queued for reprint."
                )
            );

        var service = new Service_Reprint_Dunnage(
            dunnageService.Object,
            new Mock<IService_LoggingUtility>().Object
        );

        var result = await service.ReprintAsync((string[])["load-1", "load-2"]);

        result.Data.Should().NotBeNull();
        result.Data!.QueuedCount.Should().Be(1);
        result.Data.AlreadyQueuedCount.Should().Be(1);
        result.Data.FailedCount.Should().Be(0);
    }

    [Fact]
    public async Task VolvoReprintAsync_ShouldPassUserContextAndBucketOutcomes_WhenTheLabelIsGenerated()
    {
        var generatedLabelDao = new Mock<IDao_VolvoGeneratedLabelData>();
        generatedLabelDao
            .Setup(d => d.InsertFromHistoryAsync(1, It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(1));
        generatedLabelDao
            .Setup(d => d.InsertFromHistoryAsync(2, It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<int>(
                    "This history record is already queued for reprint."
                )
            );

        var service = new Service_Reprint_Volvo(
            generatedLabelDao.Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_LoggingUtility>().Object
        );

        var result = await service.ReprintAsync((string[])["1", "2"]);

        generatedLabelDao.Verify(d => d.InsertFromHistoryAsync(1, It.IsAny<string>(), It.IsAny<int>()));
        result.Data.Should().NotBeNull();
        result.Data!.QueuedCount.Should().Be(1);
        result.Data.AlreadyQueuedCount.Should().Be(1);
    }

    [Fact]
    public async Task ReceivingReprintAsync_ShouldWriteTheLotsMarkingOntoTheQueuedRow_WhenTheHistoryRowCarriesNone()
    {
        var queuedRow = TestQueuedRow();

        var receivingService = new Mock<IService_MySQL_Receiving>();
        receivingService
            .Setup(s => s.InsertFromHistoryAsync(1))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(1));
        receivingService
            .SetupSequence(s => s.GetCurrentLabelDataAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad> { queuedRow })
            );
        receivingService
            .Setup(s => s.GetLotMarkingEnabledPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlySet<string>>(
                    new HashSet<string> { "TEST-PART" }
                )
            );

        var lotMarking = new Mock<IService_Tool_LotMarking>();
        lotMarking
            .Setup(m =>
                m.ResolveMarkingAsync(
                    "9202",
                    "TEST-PART",
                    It.IsAny<string>(),
                    It.IsAny<Enum_LotMarkingCollisionPolicy>(),
                    "TEST-VENDOR"
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_Tool_LotMarking?>(
                    new Model_Tool_LotMarking { ShapeCode = "●", ColorCode = "BLUE" }
                )
            );
        lotMarking
            .Setup(m =>
                m.ApplyMarkingToQueueRowAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var service = new Service_Reprint_Receiving(
            receivingService.Object,
            new Mock<IService_LoggingUtility>().Object,
            lotMarking.Object,
            EnabledMarkingSettings().Object
        );

        await service.ReprintAsync((string[])["1"]);

        lotMarking.Verify(m =>
            m.ApplyMarkingToQueueRowAsync(queuedRow.LoadID.ToString(), "●", "BLUE")
        );
    }

    [Fact]
    public async Task ReceivingReprintAsync_ShouldKeepTheMarkingTheQueuedRowAlreadyCarries_WhenTheHistoryRowHasOne()
    {
        var queuedRow = TestQueuedRow();
        queuedRow.HeatShapeCode = "■";
        queuedRow.HeatColorCode = "RED";

        var receivingService = new Mock<IService_MySQL_Receiving>();
        receivingService
            .Setup(s => s.InsertFromHistoryAsync(1))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(1));
        receivingService
            .SetupSequence(s => s.GetCurrentLabelDataAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad> { queuedRow })
            );

        var lotMarking = new Mock<IService_Tool_LotMarking>();

        var service = new Service_Reprint_Receiving(
            receivingService.Object,
            new Mock<IService_LoggingUtility>().Object,
            lotMarking.Object,
            EnabledMarkingSettings().Object
        );

        await service.ReprintAsync((string[])["1"]);

        lotMarking.Verify(
            m =>
                m.ResolveMarkingAsync(
                    It.IsAny<string?>(),
                    It.IsAny<string?>(),
                    It.IsAny<string?>(),
                    It.IsAny<Enum_LotMarkingCollisionPolicy>(),
                    It.IsAny<string?>()
                ),
            Times.Never
        );
        lotMarking.Verify(
            m =>
                m.ApplyMarkingToQueueRowAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ReceivingReprintAsync_ShouldLeaveTheQueuedRowUnmarked_WhenItsPartIsOffTheEnabledList()
    {
        var queuedRow = TestQueuedRow();

        var receivingService = new Mock<IService_MySQL_Receiving>();
        receivingService
            .Setup(s => s.InsertFromHistoryAsync(1))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(1));
        receivingService
            .SetupSequence(s => s.GetCurrentLabelDataAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad> { queuedRow })
            );
        receivingService
            .Setup(s => s.GetLotMarkingEnabledPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlySet<string>>(
                    new HashSet<string> { "TEST-OTHER-PART" }
                )
            );

        var lotMarking = new Mock<IService_Tool_LotMarking>();

        var service = new Service_Reprint_Receiving(
            receivingService.Object,
            new Mock<IService_LoggingUtility>().Object,
            lotMarking.Object,
            EnabledMarkingSettings().Object
        );

        await service.ReprintAsync((string[])["1"]);

        lotMarking.Verify(
            m =>
                m.ApplyMarkingToQueueRowAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ReceivingReprintAsync_ShouldLeaveTheQueuedRowUnmarked_WhenItHasNoLotNumber()
    {
        var queuedRow = TestQueuedRow();
        queuedRow.HeatLotNumber = string.Empty;

        var receivingService = new Mock<IService_MySQL_Receiving>();
        receivingService
            .Setup(s => s.InsertFromHistoryAsync(1))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(1));
        receivingService
            .SetupSequence(s => s.GetCurrentLabelDataAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad> { queuedRow })
            );
        receivingService
            .Setup(s => s.GetLotMarkingEnabledPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlySet<string>>(
                    new HashSet<string> { "TEST-PART" }
                )
            );

        var lotMarking = new Mock<IService_Tool_LotMarking>();

        var service = new Service_Reprint_Receiving(
            receivingService.Object,
            new Mock<IService_LoggingUtility>().Object,
            lotMarking.Object,
            EnabledMarkingSettings().Object
        );

        await service.ReprintAsync((string[])["1"]);

        lotMarking.Verify(
            m =>
                m.ApplyMarkingToQueueRowAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ReceivingReprintAsync_ShouldWriteNoMarking_WhenTheRowIsAlreadyQueued()
    {
        var receivingService = new Mock<IService_MySQL_Receiving>();
        receivingService
            .Setup(s => s.InsertFromHistoryAsync(1))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<int>(
                    "This history record is already queued for reprint."
                )
            );
        receivingService
            .Setup(s => s.GetCurrentLabelDataAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_ReceivingLoad>()));

        var lotMarking = new Mock<IService_Tool_LotMarking>();

        var service = new Service_Reprint_Receiving(
            receivingService.Object,
            new Mock<IService_LoggingUtility>().Object,
            lotMarking.Object,
            EnabledMarkingSettings().Object
        );

        var result = await service.ReprintAsync((string[])["1"]);

        result.Data!.AlreadyQueuedCount.Should().Be(1);
        receivingService.Verify(s => s.GetCurrentLabelDataAsync(), Times.Once);
        lotMarking.Verify(
            m =>
                m.ApplyMarkingToQueueRowAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
            Times.Never
        );
    }

    private static Model_ReceivingLoad TestQueuedRow() =>
        new()
        {
            LoadID = Guid.NewGuid(),
            PartID = "TEST-PART",
            HeatLotNumber = "9202",
            PoVendor = "TEST-VENDOR",
            IsReprint = true,
        };

    private static Mock<IService_ShipRecToolsSettings> EnabledMarkingSettings()
    {
        var settings = new Mock<IService_ShipRecToolsSettings>();
        settings.Setup(s => s.GetLotMarkingEnabledAsync()).ReturnsAsync(true);
        settings
            .Setup(s => s.GetLotMarkingCollisionPolicyAsync())
            .ReturnsAsync(Enum_LotMarkingCollisionPolicy.Probe);
        return settings;
    }
}
