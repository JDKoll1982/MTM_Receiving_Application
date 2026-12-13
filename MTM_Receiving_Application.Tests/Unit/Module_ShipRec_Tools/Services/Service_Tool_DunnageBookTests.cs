using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Services;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Tests.Unit.Module_Dunnage;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.Services;

[Collection(DunnageImagePathCollection.Name)]
public sealed class Service_Tool_DunnageBookTests : IDisposable
{
    /// <summary>The text the document draws, for the assertions that look for content.</summary>
    private static List<string> Texts(Model_PrintDocument document) =>
        (document.Blocks ?? (Model_PrintBlock[])[])
            .Select(block => block.Text ?? string.Empty)
            .Concat(
                (document.Blocks ?? (Model_PrintBlock[])[])
                    .Where(block => block.Rows is not null)
                    .SelectMany(block => block.Rows!)
                    .SelectMany(row => row)
            )
            .ToList();
    /// <summary>
    /// Puts the shared image roots back after every test, so a test that pointed them at a temporary
    /// folder cannot leave the next test - or another class - writing into a directory that has been
    /// deleted.
    /// </summary>
    public void Dispose()
    {
        Helper_DunnageImagePaths.SetRootFolder(null);
        Helper_DunnageImagePaths.SetLocalCacheRootFolder(null);
    }

    private static Model_DunnageType CreateType(int id, string name) =>
        new() { Id = id, TypeName = name };

    private static Model_DunnagePart CreatePart(
        int id,
        string partId,
        int typeId,
        string typeName,
        string homeLocation = "RECV"
    ) =>
        new()
        {
            Id = id,
            PartId = partId,
            TypeId = typeId,
            DunnageTypeName = typeName,
            HomeLocation = homeLocation,
            QuantityType = "Pieces",
        };

    private static IService_MySQL_Dunnage CreateDunnageServiceMock(
        List<Model_DunnageType> types,
        List<Model_DunnagePart> parts
    )
    {
        var mock = new Mock<IService_MySQL_Dunnage>();
        mock.Setup(service => service.GetAllTypesAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(types));
        mock.Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(parts));
        mock.Setup(service => service.GetCustomFieldsByTypeAsync(It.IsAny<int>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(new List<Model_CustomFieldDefinition>()));
        return mock.Object;
    }

    private static Service_Tool_DunnageBook CreateService(IService_MySQL_Dunnage dunnageService) =>
        new(dunnageService, new Mock<IService_LoggingUtility>().Object);

    [Fact]
    public async Task LoadDunnageGroupsAsync_ShouldGroupParts_ByTypeAndResolveCustomFieldValues()
    {
        var customFields = new List<Model_CustomFieldDefinition>
        {
            new() { DisplayOrder = 1, FieldName = "Length" },
        };

        var dunnageMock = new Mock<IService_MySQL_Dunnage>();
        dunnageMock
            .Setup(service => service.GetAllTypesAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnageType> { CreateType(1, "Pallets") }
                )
            );
        dunnageMock
            .Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>
                    {
                        CreatePart(1, "PLT-001", 1, "Pallets"),
                        CreatePart(2, "PLT-002", 1, "Pallets"),
                    }
                )
            );
        dunnageMock
            .Setup(service => service.GetCustomFieldsByTypeAsync(1))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(customFields));

        var parts = dunnageMock.Object;
        var service = CreateService(parts);

        var result = await service.LoadDunnageGroupsAsync();

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().HaveCount(1);
        var group = result.Data![0];
        group.TypeName.Should().Be("Pallets");
        group.Entries.Should().HaveCount(2);
        group.Entries[0].PartId.Should().Be("PLT-001");
    }

    [Fact]
    public async Task BuildBookAsync_ShouldReturnFailure_WhenNoEntriesAreSelected()
    {
        var dunnageService = CreateDunnageServiceMock(
            [CreateType(1, "Pallets")],
            [CreatePart(1, "PLT-001", 1, "Pallets")]
        );
        var service = CreateService(dunnageService);
        var groupsResult = await service.LoadDunnageGroupsAsync();

        var result = await service.BuildBookAsync(groupsResult.Data!, new Model_Tool_DunnageBook_Config());

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task BuildBookAsync_ShouldIncludeCoverAndTableOfContentsWithPageNumbers_WhenBothOptionsAreEnabled()
    {
        var dunnageService = CreateDunnageServiceMock(
            [CreateType(1, "Pallets")],
            [CreatePart(1, "PLT-001", 1, "Pallets")]
        );
        var service = CreateService(dunnageService);
        var groupsResult = await service.LoadDunnageGroupsAsync();
        groupsResult.Data![0].Entries[0].IsSelected = true;

        var result = await service.BuildBookAsync(
            groupsResult.Data!,
            new Model_Tool_DunnageBook_Config
            {
                CoverTitle = "My Book",
                IncludeCoverPage = true,
                IncludeTableOfContents = true,
            }
        );

        result.IsSuccess.Should().BeTrue();

        var texts = Texts(result.Data!);

        texts.Should().Contain("My Book");
        texts.Should().Contain("Table of Contents");
        texts.Should().Contain("1. Pallets (1)");
    }

    [Fact]
    public async Task BuildBookAsync_ShouldExcludeUnselectedEntries_WhenSomeEntriesAreUnselected()
    {
        var dunnageService = CreateDunnageServiceMock(
            [CreateType(1, "Pallets")],
            [
                CreatePart(1, "PLT-001", 1, "Pallets"),
                CreatePart(2, "PLT-002", 1, "Pallets"),
            ]
        );
        var service = CreateService(dunnageService);
        var groupsResult = await service.LoadDunnageGroupsAsync();
        groupsResult.Data![0].Entries[0].IsSelected = true;
        groupsResult.Data[0].Entries[1].IsSelected = false;

        var result = await service.BuildBookAsync(
            groupsResult.Data!,
            new Model_Tool_DunnageBook_Config
            {
                IncludeCoverPage = false,
                IncludeTableOfContents = false,
            }
        );

        result.IsSuccess.Should().BeTrue();

        var texts = Texts(result.Data!);

        texts.Should().Contain("PLT-001");
        texts.Should().NotContain("PLT-002");
    }

    [Fact]
    public async Task BuildBookAsync_ShouldEmbedFallbackImage_WhenPartHasNoImage()
    {
        var dunnageService = CreateDunnageServiceMock(
            [CreateType(1, "Pallets")],
            [CreatePart(1, "PLT-001", 1, "Pallets")]
        );
        var service = CreateService(dunnageService);
        var groupsResult = await service.LoadDunnageGroupsAsync();
        groupsResult.Data![0].Entries[0].IsSelected = true;

        var result = await service.BuildBookAsync(
            groupsResult.Data!,
            new Model_Tool_DunnageBook_Config
            {
                IncludeCoverPage = false,
                IncludeTableOfContents = false,
            }
        );

        result.IsSuccess.Should().BeTrue();
        result
            .Data!.Blocks.Should()
            .Contain(block =>
                block.Kind == Enum_PrintBlockKind.Image
                && block.Image != null
                && block.Image.Length > 0
            );
    }

    [Fact]
    public async Task BuildBookAsync_ShouldEmbedSharedRootImage_WhenCachedCopyIsStale()
    {
        var sharedRoot = Path.Combine(
            Path.GetTempPath(),
            $"dunnage-book-shared-{Guid.NewGuid():N}"
        );
        var cacheRoot = Path.Combine(
            Path.GetTempPath(),
            $"dunnage-book-cache-{Guid.NewGuid():N}"
        );
        var sharedImagePath = Path.Combine(sharedRoot, "Parts", "Test.png");
        var cachedImagePath = Path.Combine(cacheRoot, "Parts", "Test.png");

        try
        {
            Helper_DunnageImagePaths.SetRootFolder(sharedRoot);
            Helper_DunnageImagePaths.SetLocalCacheRootFolder(cacheRoot);

            Directory.CreateDirectory(Path.GetDirectoryName(sharedImagePath)!);
            Directory.CreateDirectory(Path.GetDirectoryName(cachedImagePath)!);
            var sharedBytes = new byte[] { 0x01, 0x02, 0x03, 0x04 };
            var staleCachedBytes = new byte[] { 0x09, 0x08, 0x07, 0x06 };
            File.WriteAllBytes(sharedImagePath, sharedBytes);
            File.WriteAllBytes(cachedImagePath, staleCachedBytes);

            var dunnageService = CreateDunnageServiceMock(
                [CreateType(1, "Pallets")],
                [CreatePart(1, "PLT-001", 1, "Pallets")]
            );
            var service = CreateService(dunnageService);
            var groupsResult = await service.LoadDunnageGroupsAsync();
            var entry = groupsResult.Data![0].Entries[0];
            entry.IsSelected = true;
            entry.Part.ImagePath = "Parts/Test.png";

            var result = await service.BuildBookAsync(
                groupsResult.Data!,
                new Model_Tool_DunnageBook_Config
                {
                    IncludeCoverPage = false,
                    IncludeTableOfContents = false,
                }
            );

            result.IsSuccess.Should().BeTrue();

            var photo = result
                .Data!.Blocks!.Single(block => block.Kind == Enum_PrintBlockKind.Image)
                .Image;

            photo.Should().Equal(sharedBytes, "the shared root is the source of truth");
            photo.Should().NotEqual(staleCachedBytes);
        }
        finally
        {
            Helper_DunnageImagePaths.SetRootFolder(null);
            Helper_DunnageImagePaths.SetLocalCacheRootFolder(null);
            if (Directory.Exists(sharedRoot))
            {
                Directory.Delete(sharedRoot, true);
            }

            if (Directory.Exists(cacheRoot))
            {
                Directory.Delete(cacheRoot, true);
            }
        }
    }
}
