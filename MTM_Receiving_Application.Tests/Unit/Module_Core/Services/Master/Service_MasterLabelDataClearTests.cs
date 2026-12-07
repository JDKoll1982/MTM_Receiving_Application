using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Services.Master;

public sealed class Service_MasterLabelDataClearTests
{
    private readonly Mock<IDao_MasterLabelData> _dao = new();
    private readonly Mock<IService_LoggingUtility> _logger = new();

    [Fact]
    public async Task ClearAsync_ShouldClearOnlyTheOperatorsRows_WhenTheOrdinaryClearRuns()
    {
        _dao.Setup(dao => dao.ClearByOperatorAsync("Receiving", 6229, false))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(3));

        var service = new Service_MasterLabelData(_dao.Object, _logger.Object);

        var result = await service.ClearAsync("Receiving", 6229, clearAll: false);

        result.IsSuccess.Should().BeTrue();
        _dao.Verify(dao => dao.ClearByOperatorAsync("Receiving", 6229, false), Times.Once);
    }

    [Fact]
    public async Task ClearAsync_ShouldClearEveryOperatorsRows_WhenTheClearEverythingFormRuns()
    {
        _dao.Setup(dao => dao.ClearByOperatorAsync("Volvo", 6229, true))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<int>(12));

        var service = new Service_MasterLabelData(_dao.Object, _logger.Object);

        var result = await service.ClearAsync("Volvo", 6229, clearAll: true);

        result.IsSuccess.Should().BeTrue();
        _dao.Verify(dao => dao.ClearByOperatorAsync("Volvo", 6229, true), Times.Once);
    }

    [Fact]
    public async Task ClearAsync_ShouldReturnAFailedResult_WhenTheDaoFails()
    {
        _dao.Setup(dao => dao.ClearByOperatorAsync("Dunnage", 6229, false))
            .ReturnsAsync(Model_Dao_Result_Factory.Failure<int>("delete exploded"));

        var service = new Service_MasterLabelData(_dao.Object, _logger.Object);

        var result = await service.ClearAsync("Dunnage", 6229, clearAll: false);

        result.IsSuccess.Should().BeFalse("a DAO failure must surface as a failed result");
        result.ErrorMessage.Should().Contain("delete exploded");
    }
}
