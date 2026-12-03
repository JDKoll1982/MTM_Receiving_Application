using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Reporting.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reporting.Services;

public sealed class Service_ReportingDunnageImagesTests
{
    [Fact]
    public async Task GetPartImagePathsAsync_PartsWithStoredPhotos_ReturnsAbsolutePathsByPartId()
    {
        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>
                    {
                        new() { PartId = "PART-A", ImagePath = "Bulk/PART-A.png" },
                        new() { PartId = "PART-B", ImagePath = null },
                    }
                )
            );

        var imageStorage = new Mock<IService_DunnageImageStorage>();
        imageStorage
            .Setup(storage => storage.GetDisplayAbsolutePath("Bulk/PART-A.png"))
            .Returns(@"C:\images\Bulk\PART-A.png");

        var service = new Service_ReportingDunnageImages(
            dunnageService.Object,
            imageStorage.Object,
            new Mock<IService_LoggingUtility>().Object
        );

        var imagePaths = await service.GetPartImagePathsAsync();

        imagePaths.Should().HaveCount(1);
        imagePaths["PART-A"].Should().Be(@"C:\images\Bulk\PART-A.png");
        imagePaths.ContainsKey("PART-B").Should().BeFalse();
    }

    [Fact]
    public async Task GetPartImagePathsAsync_PartLookupFails_ReturnsEmptyMap()
    {
        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_DunnagePart>>("parts unavailable")
            );

        var service = new Service_ReportingDunnageImages(
            dunnageService.Object,
            new Mock<IService_DunnageImageStorage>().Object,
            new Mock<IService_LoggingUtility>().Object
        );

        var imagePaths = await service.GetPartImagePathsAsync();

        imagePaths.Should().BeEmpty();
    }
}
