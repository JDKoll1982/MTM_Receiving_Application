using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Core.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Services.Master;

public sealed class Service_MasterLabelDataTests
{
    private readonly Mock<IDao_MasterLabelData> _dao = new();
    private readonly Mock<IService_LoggingUtility> _logger = new();

    [Fact]
    public async Task SaveAsync_ShouldSendEveryLabelInOneCall_WhenSeveralLabelsArePending()
    {
        IReadOnlyList<Model_MasterLabel>? sent = null;
        _dao.Setup(dao => dao.InsertManyAsync(It.IsAny<IReadOnlyList<Model_MasterLabel>>()))
            .Callback<IReadOnlyList<Model_MasterLabel>>(labels => sent = labels)
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(2));

        var service = CreateService();
        var labels = new List<Model_MasterLabel> { Label(1), Label(2) };

        var result = await service.SaveAsync("Receiving", labels);

        result.IsSuccess.Should().BeTrue();
        sent.Should().NotBeNull();
        sent.Should().HaveCount(2, "a save must not split the pending labels");
        _dao.Verify(
            dao => dao.InsertManyAsync(It.IsAny<IReadOnlyList<Model_MasterLabel>>()),
            Times.Once
        );
    }

    [Fact]
    public async Task GetByOperatorAsync_ShouldPassModuleAndOperator_WhenReading()
    {
        _dao.Setup(dao => dao.GetByOperatorAsync("Dunnage", 6229))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_MasterLabel>()));

        var service = CreateService();

        await service.GetByOperatorAsync("Dunnage", 6229);

        _dao.Verify(dao => dao.GetByOperatorAsync("Dunnage", 6229), Times.Once);
    }

    [Fact]
    public async Task SaveAsync_ShouldReturnAFailedResult_WhenTheDaoFails()
    {
        _dao.Setup(dao => dao.InsertManyAsync(It.IsAny<IReadOnlyList<Model_MasterLabel>>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Failure<int>("insert exploded"));

        var service = CreateService();

        var result = await service.SaveAsync("Volvo", new List<Model_MasterLabel> { Label(1) });

        result.IsSuccess.Should().BeFalse("a DAO failure must surface as a failed result");
        result.ErrorMessage.Should().Contain("insert exploded");
    }

    [Fact]
    public async Task SaveAsync_ShouldWriteNothing_WhenTheLabelListIsEmpty()
    {
        var service = CreateService();

        var result = await service.SaveAsync("Receiving", Array.Empty<Model_MasterLabel>());

        result.IsSuccess.Should().BeTrue();
        _dao.Verify(
            dao => dao.InsertManyAsync(It.IsAny<IReadOnlyList<Model_MasterLabel>>()),
            Times.Never,
            "an empty save must not reach the database"
        );
    }

    private Service_MasterLabelData CreateService() => new(_dao.Object, _logger.Object);

    private static Model_MasterLabel Label(int labelIndex) =>
        new()
        {
            Module = "Receiving",
            OperatorEmployeeNumber = 6229,
            OperatorName = "TEST-OPERATOR",
            WorkDate = new DateOnly(2026, 12, 7),
            PoNumber = "TEST-PO",
            PartId = "TEST-PART",
            Location = "TEST-LOC",
            PieceQuantity = 192m,
            SourceRowCount = 4,
            LotNumbers = "TEST-LOT-1|TEST-LOT-2|TEST-LOT-3|TEST-LOT-4",
            RowData = "TEST-1|48|TEST-LOT-1|TEST-LOC",
            LabelIndex = labelIndex,
            CreatedBy = "TEST-OPERATOR",
        };
}
