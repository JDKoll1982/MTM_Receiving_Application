using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Services;

public sealed class Service_LabelDieLocationTests
{
    private const string WarehouseCode = "002";

    private static Service_LabelDieLocation CreateService(
        Mock<IService_InforVisual> inforVisual,
        Mock<IService_LabelRack>? rack = null
    ) =>
        new(
            inforVisual.Object,
            (rack ?? new Mock<IService_LabelRack>()).Object,
            new Mock<IService_LoggingUtility>().Object
        );

    private static Model_InforVisualPartDie PartDie(
        string partNumber,
        string dieNumber,
        bool dieFound,
        string dieLocation
    ) =>
        new()
        {
            PartNumber = partNumber,
            DieNumber = dieNumber,
            DieFound = dieFound,
            DieLocation = dieLocation,
        };

    private static void SetupPartDie(
        Mock<IService_InforVisual> inforVisual,
        string partNumber,
        Model_InforVisualPartDie? die
    ) =>
        inforVisual
            .Setup(service => service.GetPartDieAsync(partNumber))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<Model_InforVisualPartDie?>(die));

    private static void SetupLocation(
        Mock<IService_LabelRack> rack,
        string location,
        bool exists
    ) =>
        rack.Setup(service =>
                service.ValidateLocationAsync(location, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow(location, exists))
            );

    [Fact]
    public async Task ResolvePartAsync_ShouldReturnTheValidatedEntry_WhenThePartHasADieWithARealLocation()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        SetupPartDie(
            inforVisual,
            "00262100",
            PartDie("00262100", "FGT0304-01", true, "u-d0-12")
        );
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service =>
                service.ValidateLocationAsync("u-d0-12", It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow("U-D0-12", true))
            );

        var result = await CreateService(inforVisual, rack).ResolvePartAsync(" 00262100 ");

        result.IsSuccess.Should().BeTrue();
        result.Data!.PartNumber.Should().Be("00262100");
        result.Data!.DieNumber.Should().Be("FGT0304-01");
        result.Data!.Location.Should().Be("U-D0-12");
    }

    [Fact]
    public async Task ResolvePartAsync_ShouldBlockThePart_WhenItHasNoAssociatedDie()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        SetupPartDie(inforVisual, "777395", PartDie("777395", "FGT", false, string.Empty));

        var result = await CreateService(inforVisual).ResolvePartAsync("777395");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("no associated die");
    }

    [Fact]
    public async Task ResolvePartAsync_ShouldBlockThePart_WhenTheDieIsThePlaceholderFGT0001_01()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        SetupPartDie(
            inforVisual,
            "1722097",
            PartDie("1722097", "FGT0001-01", true, "R-A0-01")
        );

        var result = await CreateService(inforVisual).ResolvePartAsync("1722097");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("FGT0001-01");
    }

    [Fact]
    public async Task ResolvePartAsync_ShouldBlockThePart_WhenTheDieHasNoLocation()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        SetupPartDie(
            inforVisual,
            "00262100",
            PartDie("00262100", "FGT0342-01", true, string.Empty)
        );

        var result = await CreateService(inforVisual).ResolvePartAsync("00262100");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("has no location");
    }

    [Fact]
    public async Task ResolvePartAsync_ShouldBlockThePart_WhenTheDieLocationIsNotInWarehouse002()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        SetupPartDie(
            inforVisual,
            "00262100",
            PartDie("00262100", "FGT0304-01", true, "L4")
        );
        var rack = new Mock<IService_LabelRack>();
        SetupLocation(rack, "L4", false);

        var result = await CreateService(inforVisual, rack).ResolvePartAsync("00262100");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("not found in Infor Visual warehouse 002");
    }

    [Fact]
    public async Task ResolvePartAsync_ShouldFail_WhenThePartDoesNotExistInInforVisual()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        SetupPartDie(inforVisual, "NOPE", null);

        var result = await CreateService(inforVisual).ResolvePartAsync("NOPE");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("was not found in Infor Visual");
    }

    [Fact]
    public async Task ResolvePartAsync_ShouldFail_WhenInforVisualCannotBeRead()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetPartDieAsync("00262100"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_InforVisualPartDie?>(
                    "server unavailable"
                )
            );

        var result = await CreateService(inforVisual).ResolvePartAsync("00262100");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("could not be verified");
    }

    [Fact]
    public async Task GetDiesInRangeAsync_ShouldSwapNormalizeAndMapTheRange_WhenTheBoundsAreReversed()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service =>
                service.GetDiesInLocationRangeAsync(
                    "R-A0-01",
                    "R-A0-10",
                    WarehouseCode,
                    1000
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualDieLocationRow>
                    {
                        new()
                        {
                            PartNumber = "00262100",
                            DieNumber = "FGT0304-01",
                            DieLocation = "R-A0-09",
                        },
                        new()
                        {
                            PartNumber = "777395",
                            DieNumber = "FGT0001-01",
                            DieLocation = "R-A0-09",
                        },
                    }
                )
            );

        var result = await CreateService(inforVisual).GetDiesInRangeAsync("r-a0-10", "R-A0-01");

        result.IsSuccess.Should().BeTrue();
        result.Data!.Should().ContainSingle();
        result.Data![0].PartNumber.Should().Be("00262100");
        result.Data![0].DieNumber.Should().Be("FGT0304-01");
        result.Data![0].Location.Should().Be("R-A0-09");
    }

    [Fact]
    public async Task GetDiesInRangeAsync_ShouldRefuseDifferentPrefixes_WhenTheBoundsDoNotMatch()
    {
        var inforVisual = new Mock<IService_InforVisual>();

        var result = await CreateService(inforVisual).GetDiesInRangeAsync("R-A0-01", "X-L2-06");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("same rack, bay and height");
        inforVisual.Verify(
            service =>
                service.GetDiesInLocationRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task GetDiesInRangeAsync_ShouldRefuseAMissingBound_WhenOnlyOneLocationIsGiven()
    {
        var result = await CreateService(new Mock<IService_InforVisual>())
            .GetDiesInRangeAsync("R-A0-01", "");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Start Location and a Stop Location");
    }

    [Fact]
    public async Task GetDiesInRangeAsync_ShouldFail_WhenInforVisualCannotBeRead()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service =>
                service.GetDiesInLocationRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_InforVisualDieLocationRow>>(
                    "server unavailable"
                )
            );

        var result = await CreateService(inforVisual).GetDiesInRangeAsync("R-A0-01", "R-A0-10");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("could not be read from Infor Visual");
    }

    [Fact]
    public async Task SearchPartsAsync_ShouldReturnInforVisualMatches_WhenATermIsGiven()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.FuzzySearchPartsAsync("777"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_FuzzySearchResult>
                    {
                        new()
                        {
                            Key = "777395",
                            Label = "777395",
                            Detail = "Support Pan",
                        },
                    }
                )
            );

        var result = await CreateService(inforVisual).SearchPartsAsync("777");

        result.IsSuccess.Should().BeTrue();
        result.Data!.Should().ContainSingle(item => item.Label == "777395");
    }

    [Fact]
    public async Task SearchPartsAsync_ShouldReturnEmpty_WhenTheTermIsBlank()
    {
        var inforVisual = new Mock<IService_InforVisual>();

        var result = await CreateService(inforVisual).SearchPartsAsync("   ");

        result.IsSuccess.Should().BeTrue();
        result.Data!.Should().BeEmpty();
        inforVisual.Verify(
            service => service.FuzzySearchPartsAsync(It.IsAny<string>()),
            Times.Never
        );
    }
}
