using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Services;

public sealed class Service_LabelHomeLocationTests
{
    private static Service_LabelHomeLocation CreateService(
        Mock<IService_MySQL_Dunnage> dunnage,
        Mock<IService_InforVisual> inforVisual,
        Mock<IService_LabelRack>? rack = null
    ) =>
        new(
            dunnage.Object,
            inforVisual.Object,
            (rack ?? new Mock<IService_LabelRack>()).Object,
            new Mock<IService_LoggingUtility>().Object
        );

    private static Model_DunnagePart Part(
        string partId,
        string homeLocation = "",
        string typeName = "Bags"
    ) =>
        new()
        {
            Id = 1,
            PartId = partId,
            DunnageTypeName = typeName,
            HomeLocation = homeLocation,
        };

    private static Model_FuzzySearchResult VisualPart(string partId, string detail = "description") =>
        new()
        {
            Key = partId,
            Label = partId,
            Detail = detail,
        };

    [Fact]
    public async Task SearchParts_ShouldOfferAPartHeldInBothListsOnceAsNonInventoried_WhenItMatches()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.SearchPartsAsync("K", null))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_DunnagePart> { Part("K-1", "v-n0-19") }));
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.FuzzySearchPartsAsync("K"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_FuzzySearchResult>
                    {
                        VisualPart("K-1"),
                        VisualPart("K-2"),
                    }
                )
            );

        var result = await CreateService(dunnage, inforVisual).SearchPartsAsync("K");

        result.IsSuccess.Should().BeTrue();
        result.Data!.Select(item => item.PartNumber).Should().Equal("K-1", "K-2");
        result.Data![0].IsNonInventoried.Should().BeTrue();
        result.Data![0].StoredHomeLocation.Should().Be("V-N0-19");
        result.Data![1].IsNonInventoried.Should().BeFalse();
        result.Data![1].StoredHomeLocation.Should().BeEmpty();
    }

    [Fact]
    public async Task SearchParts_ShouldStillReturnInforVisualMatches_WhenTheDunnageSearchFails()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.SearchPartsAsync("K", null))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_DunnagePart>>("dunnage offline")
            );
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.FuzzySearchPartsAsync("K"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_FuzzySearchResult> { VisualPart("K-2") }
                )
            );

        var result = await CreateService(dunnage, inforVisual).SearchPartsAsync("K");

        result.IsSuccess.Should().BeTrue();
        result.Data!.Should().ContainSingle(item => item.PartNumber == "K-2");
    }

    [Fact]
    public async Task SearchParts_ShouldFail_WhenNeitherSourceCanBeRead()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.SearchPartsAsync("K", null))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_DunnagePart>>("dunnage offline")
            );
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.FuzzySearchPartsAsync("K"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_FuzzySearchResult>>("visual offline")
            );

        var result = await CreateService(dunnage, inforVisual).SearchPartsAsync("K");

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task ResolvePart_ShouldReturnTheNonInventoriedPartWithItsStoredLocation_WhenThePartIsInBothLists()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetPartByIdAsync("K-1"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(Part("K-1", " v-n0-19 ")));
        var inforVisual = new Mock<IService_InforVisual>();

        var result = await CreateService(dunnage, inforVisual).ResolvePartAsync("K-1");

        result.IsSuccess.Should().BeTrue();
        result.Data!.IsNonInventoried.Should().BeTrue();
        result.Data!.PartNumber.Should().Be("K-1");
        result.Data!.StoredHomeLocation.Should().Be("V-N0-19");
        inforVisual.Verify(service => service.PartExistsAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ResolvePart_ShouldReturnAVisualPartWithoutALocation_WhenOnlyInforVisualHasIt()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetPartByIdAsync("MTM-40892-B"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_DunnagePart>("No record found")
            );
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.PartExistsAsync("MTM-40892-B"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(true));

        var result = await CreateService(dunnage, inforVisual).ResolvePartAsync(" MTM-40892-B ");

        result.IsSuccess.Should().BeTrue();
        result.Data!.IsNonInventoried.Should().BeFalse();
        result.Data!.PartNumber.Should().Be("MTM-40892-B");
        result.Data!.StoredHomeLocation.Should().BeEmpty();
    }

    [Fact]
    public async Task ResolvePart_ShouldFail_WhenNeitherSourceHasThePart()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetPartByIdAsync("NOPE"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_DunnagePart>("No record found")
            );
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.PartExistsAsync("NOPE"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(false));

        var result = await CreateService(dunnage, inforVisual).ResolvePartAsync("NOPE");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("not found");
    }

    [Fact]
    public async Task ResolvePart_ShouldFail_WhenInforVisualCannotBeChecked()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetPartByIdAsync("MTM-1"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_DunnagePart>("No record found")
            );
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.PartExistsAsync("MTM-1"))
            .ReturnsAsync(Model_Dao_Result_Factory.Failure<bool>("server offline"));

        var result = await CreateService(dunnage, inforVisual).ResolvePartAsync("MTM-1");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("could not be verified");
    }

    [Fact]
    public async Task SaveHomeLocation_ShouldUpdateThePart_WhenTheNewLocationDiffersFromTheStoredOne()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetPartByIdAsync("K-1"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(Part("K-1", "V-N0-19")));
        dunnage
            .Setup(service => service.UpdatePartAsync(It.IsAny<Model_DunnagePart>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>())
            .SaveHomeLocationAsync("K-1", "a-14-b2");

        result.IsSuccess.Should().BeTrue();
        dunnage.Verify(
            service =>
                service.UpdatePartAsync(
                    It.Is<Model_DunnagePart>(part => part.HomeLocation == "A-14-B2")
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task SaveHomeLocation_ShouldSkipTheWrite_WhenTheStoredLocationAlreadyMatches()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetPartByIdAsync("K-1"))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(Part("K-1", "V-N0-19")));

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>())
            .SaveHomeLocationAsync("K-1", "v-n0-19");

        result.IsSuccess.Should().BeTrue();
        dunnage.Verify(
            service => service.UpdatePartAsync(It.IsAny<Model_DunnagePart>()),
            Times.Never
        );
    }

    [Fact]
    public async Task SaveHomeLocation_ShouldFail_WhenThePartCannotBeLoaded()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetPartByIdAsync("GONE"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_DunnagePart>("No record found")
            );

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>())
            .SaveHomeLocationAsync("GONE", "V-N0-19");

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateLocation_ShouldUseTheRackLabelsOwnCheck_WhenALocationIsGiven()
    {
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service => service.ValidateLocationAsync("v-n0-19", default))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow("V-N0-19", true))
            );

        var result = await CreateService(
                new Mock<IService_MySQL_Dunnage>(),
                new Mock<IService_InforVisual>(),
                rack
            )
            .ValidateLocationAsync("v-n0-19");

        result.IsSuccess.Should().BeTrue();
        result.Data!.Location.Should().Be("V-N0-19");
        result.Data!.Exists.Should().BeTrue();
    }

    [Fact]
    public async Task GetPartsInRangeAsync_ShouldReturnPartsInsideTheRangeOrderedByLocation_WhenPartsHaveSavedHomeLocations()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>
                    {
                        Part("K-2", "v-n0-03"),
                        Part("K-1", "V-N0-01"),
                        Part("OUT", "V-N1-01"),
                        Part("BLANK", ""),
                    }
                )
            );
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service => service.ValidateLocationAsync("V-N0-01", It.IsAny<System.Threading.CancellationToken>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow("V-N0-01", true))
            );
        rack.Setup(service => service.ValidateLocationAsync("V-N0-03", It.IsAny<System.Threading.CancellationToken>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow("V-N0-03", true))
            );

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>(), rack)
            .GetPartsInRangeAsync("V-N0-01", "V-N0-03");

        result.IsSuccess.Should().BeTrue();
        result.Data!.Select(row => row.PartNumber).Should().Equal("K-1", "K-2");
        result.Data!.Select(row => row.Location).Should().Equal("V-N0-01", "V-N0-03");
        result.Data!.Should().OnlyContain(row => row.IsReady && row.IsNonInventoried);
        rack.Verify(
            service => service.ValidateLocationAsync("V-N1-01", It.IsAny<System.Threading.CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task GetPartsInRangeAsync_ShouldSwapAndPadTheBounds_WhenStopIsBeforeStart()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_DunnagePart> { Part("K-1", "V-N0-05") })
            );
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service => service.ValidateLocationAsync("V-N0-05", It.IsAny<System.Threading.CancellationToken>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow("V-N0-05", true))
            );

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>(), rack)
            .GetPartsInRangeAsync("v-n0-5", "v-n0-1");

        result.IsSuccess.Should().BeTrue();
        var row = result.Data.Should().ContainSingle().Subject;
        row.PartNumber.Should().Be("K-1");
        row.Location.Should().Be("V-N0-05");
    }

    [Fact]
    public async Task GetPartsInRangeAsync_ShouldMarkTheRowInvalidLocation_WhenTheStoredLocationIsNotInInforVisual()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_DunnagePart> { Part("K-1", "V-N0-01") })
            );
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service => service.ValidateLocationAsync("V-N0-01", It.IsAny<System.Threading.CancellationToken>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow("V-N0-01", false))
            );

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>(), rack)
            .GetPartsInRangeAsync("V-N0-01", "V-N0-02");

        result.IsSuccess.Should().BeTrue();
        var row = result.Data.Should().ContainSingle().Subject;
        row.Status.Should().Be(Enum_HomeLocationStatus.InvalidLocation);
        row.Location.Should().Be("V-N0-01");
    }

    [Fact]
    public async Task GetPartsInRangeAsync_ShouldReturnEmpty_WhenNoPartsHaveAHomeLocationInTheRange()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_DunnagePart> { Part("OUT", "V-N1-01") })
            );
        var rack = new Mock<IService_LabelRack>();

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>(), rack)
            .GetPartsInRangeAsync("V-N0-01", "V-N0-10");

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().BeEmpty();
        rack.Verify(
            service => service.ValidateLocationAsync(It.IsAny<string>(), It.IsAny<System.Threading.CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task GetPartsInRangeAsync_ShouldFailWithoutReadingParts_WhenTheBoundsHaveDifferentPrefixes()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>())
            .GetPartsInRangeAsync("V-N0-01", "V-N1-10");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("same rack");
        dunnage.Verify(service => service.GetAllPartsAsync(), Times.Never);
    }

    [Fact]
    public async Task GetPartsInRangeAsync_ShouldFailWithoutReadingParts_WhenABoundIsMissing()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>())
            .GetPartsInRangeAsync("", "V-N0-10");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Enter both");
        dunnage.Verify(service => service.GetAllPartsAsync(), Times.Never);
    }

    [Fact]
    public async Task GetPartsInRangeAsync_ShouldFail_WhenTheReceivingAppPartsCannotBeRead()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Failure<List<Model_DunnagePart>>("mysql offline"));

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>())
            .GetPartsInRangeAsync("V-N0-01", "V-N0-10");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("home locations could not be read");
    }

    [Fact]
    public async Task GetPartsInRangeAsync_ShouldFail_WhenALocationCannotBeVerified()
    {
        var dunnage = new Mock<IService_MySQL_Dunnage>();
        dunnage
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_DunnagePart> { Part("K-1", "V-N0-01") })
            );
        var rack = new Mock<IService_LabelRack>();
        rack.Setup(service => service.ValidateLocationAsync("V-N0-01", It.IsAny<System.Threading.CancellationToken>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_RackLabelLocationRow>("visual offline")
            );

        var result = await CreateService(dunnage, new Mock<IService_InforVisual>(), rack)
            .GetPartsInRangeAsync("V-N0-01", "V-N0-10");

        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("could not be verified");
    }
}
