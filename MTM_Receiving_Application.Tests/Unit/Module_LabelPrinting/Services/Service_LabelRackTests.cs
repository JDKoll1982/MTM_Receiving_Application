using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Services;

public sealed class Service_LabelRackTests
{
    private const string WarehouseCode = "002";

    private static Service_LabelRack CreateService(Mock<IService_InforVisual> inforVisual) =>
        new(inforVisual.Object, new Mock<IService_LoggingUtility>().Object);

    private static Model_InforVisualLocationRow Row(string locationId) =>
        new() { LocationId = locationId, WarehouseCode = WarehouseCode };

    [Fact]
    public async Task ValidateLocationAsync_ShouldReportFoundAndCanonicalize_WhenInforVisualHasTheLocation()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.LocationExistsAsync("DC-E1-10", WarehouseCode))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(true));

        var result = await CreateService(inforVisual).ValidateLocationAsync("dce110");

        result.IsSuccess.Should().BeTrue();
        result.Data!.Location.Should().Be("DC-E1-10");
        result.Data.Exists.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateLocationsAsync_ShouldMarkOnlyTheReturnedLocationsFound_WhenARangeHasGaps()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service =>
                service.GetLocationsInRangeAsync(
                    "DC-E1-10",
                    "DC-E1-12",
                    WarehouseCode,
                    It.IsAny<int>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualLocationRow> { Row("DC-E1-10"), Row("DC-E1-12") }
                )
            );

        var result = await CreateService(inforVisual)
            .ValidateLocationsAsync(
                (string[])["DC-E1-10", "DC-E1-11", "DC-E1-12"]
            );

        result.IsSuccess.Should().BeTrue();
        result.Data!.Select(row => row.Location).Should().Equal("DC-E1-10", "DC-E1-11", "DC-E1-12");
        result.Data!.Select(row => row.Exists).Should().Equal(true, false, true);
        result.Data![1].StatusText.Should().Be("Missing");

        inforVisual.Verify(
            service =>
                service.GetLocationsInRangeAsync(
                    "DC-E1-10",
                    "DC-E1-12",
                    WarehouseCode,
                    It.IsAny<int>()
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task ValidateLocationsAsync_ShouldReturnAFailure_WhenInforVisualCannotBeRead()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service =>
                service.GetLocationsInRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_InforVisualLocationRow>>(
                    "server unavailable"
                )
            );

        var result = await CreateService(inforVisual)
            .ValidateLocationsAsync((string[])["DC-E1-10", "DC-E1-11"]);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("could not be verified");
    }

    [Fact]
    public async Task ValidateLocationsAsync_ShouldRefuseAnEmptyList_WhenNothingWasGenerated()
    {
        var result = await CreateService(new Mock<IService_InforVisual>())
            .ValidateLocationsAsync((string[])[]);

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("no locations");
    }
}
