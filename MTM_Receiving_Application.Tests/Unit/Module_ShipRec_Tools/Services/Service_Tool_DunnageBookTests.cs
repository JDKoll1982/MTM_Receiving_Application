using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Tests.Unit.Module_Dunnage;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.Services;

[Collection(DunnageImagePathCollection.Name)]
public sealed class Service_Tool_DunnageBookTests : IDisposable
{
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
        List<Model_DunnagePart> parts,
        List<Model_CustomFieldDefinition>? customFields = null
    )
    {
        var mock = new Mock<IService_MySQL_Dunnage>();
        mock.Setup(service => service.GetAllTypesAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(types));
        mock.Setup(service => service.GetAllPartsAsync())
            .ReturnsAsync(Model_Dao_Result_Factory.Success(parts));
        mock.Setup(service => service.GetCustomFieldsByTypeAsync(It.IsAny<int>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(customFields ?? new List<Model_CustomFieldDefinition>())
            );
        return mock.Object;
    }

    private static Service_Tool_DunnageBook CreateService(IService_MySQL_Dunnage dunnageService) =>
        new(dunnageService, new Mock<IService_LoggingUtility>().Object);

    private static Model_PrintReferenceBook Book(Model_PrintDocument document) =>
        (document.Blocks ?? (Model_PrintBlock[])[])
            .Single(block => block.Kind == Enum_PrintBlockKind.ReferenceBook)
            .ReferenceBook!;

    [Fact]
    public async Task LoadDunnageGroupsAsync_ShouldGroupParts_ByTypeAndResolveCustomFieldValues()
    {
        var customFields = new List<Model_CustomFieldDefinition>
        {
            new() { DisplayOrder = 1, FieldName = "Length" },
        };
        var part = CreatePart(1, "PLT-001", 1, "Pallets");
        part.SetUdcValue(1, "48 in");
        var service = CreateService(
            CreateDunnageServiceMock(
                [CreateType(1, "Pallets")],
                [part, CreatePart(2, "PLT-002", 1, "Pallets")],
                customFields
            )
        );

        var result = await service.LoadDunnageGroupsAsync();

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        var group = result.Data![0];
        group.TypeName.Should().Be("Pallets");
        group.Entries.Should().HaveCount(2);
        group.Entries[0].PartId.Should().Be("PLT-001");
    }

    [Fact]
    public async Task BuildBookAsync_ShouldReturnFailure_WhenNoEntriesAreSelected()
    {
        var service = CreateService(
            CreateDunnageServiceMock([CreateType(1, "Pallets")], [CreatePart(1, "PLT-001", 1, "Pallets")])
        );
        var groupsResult = await service.LoadDunnageGroupsAsync();

        var result = await service.BuildBookAsync(groupsResult.Data!, new Model_Tool_DunnageBook_Config());

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task BuildBookAsync_ShouldCaptureTitleMetadataAndPageRanges_WhenBothOptionsAreEnabled()
    {
        var service = CreateService(
            CreateDunnageServiceMock([CreateType(1, "Pallets")], [CreatePart(1, "PLT-001", 1, "Pallets")])
        );
        var groupsResult = await service.LoadDunnageGroupsAsync();
        groupsResult.Data![0].Entries[0].IsSelected = true;

        var result = await service.BuildBookAsync(
            groupsResult.Data!,
            new Model_Tool_DunnageBook_Config
            {
                CoverTitle = " My Book ",
                IncludeCoverPage = true,
                IncludeTableOfContents = true,
            }
        );

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var book = Book(result.Data!);
        book.Title.Should().Be("My Book");
        book.GeneratedBy.Should().Be(Environment.UserName);
        book.GeneratedOn.Should().Be(DateTime.Now.ToString("MMMM d, yyyy"));
        book.IncludeCover.Should().BeTrue();
        book.IncludeContents.Should().BeTrue();
        book.Sections.Should().ContainSingle();
        book.Sections[0].Cards.Should().ContainSingle();

        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            result.Data!,
            new Model_PrintOptions(),
            new RectangleF(0f, 0f, 215.9f, 279.4f),
            new SizeF(215.9f, 279.4f)
        );

        plan.Count.Should().Be(3);
        var contentsText = string.Join(
            " ",
            plan.Pages[1].Reference!.Elements.SelectMany(element => element.Lines ?? (string[])[])
        );
        contentsText.Should().Contain("Pallets");
        contentsText.Should().Contain("3");
    }

    [Fact]
    public async Task BuildBookAsync_ShouldExcludeUnselectedEntries_WhenSomeEntriesAreUnselected()
    {
        var service = CreateService(
            CreateDunnageServiceMock(
                [CreateType(1, "Pallets")],
                [CreatePart(1, "PLT-001", 1, "Pallets"), CreatePart(2, "PLT-002", 1, "Pallets")]
            )
        );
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

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var ids = Book(result.Data!).Sections.SelectMany(section => section.Cards).Select(card => card.PartId);
        ids.Should().Contain("PLT-001").And.NotContain("PLT-002");
    }

    [Fact]
    public async Task BuildBookAsync_ShouldPreserveResolvedFields_WhenPartHasCustomValues()
    {
        var part = CreatePart(1, "PLT-001", 1, "Pallets");
        part.SetUdcValue(1, "48 in");
        part.SetUdcValue(2, "Wood");
        var fields = new List<Model_CustomFieldDefinition>
        {
            new() { DisplayOrder = 2, FieldName = "Material" },
            new() { DisplayOrder = 1, FieldName = "Length" },
        };
        var service = CreateService(
            CreateDunnageServiceMock([CreateType(1, "Pallets")], [part], fields)
        );
        var groupsResult = await service.LoadDunnageGroupsAsync();
        groupsResult.Data![0].Entries[0].IsSelected = true;

        var result = await service.BuildBookAsync(groupsResult.Data!, new Model_Tool_DunnageBook_Config());

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var fieldsOnCard = Book(result.Data!).Sections[0].Cards[0].Fields;
        fieldsOnCard.Select(field => field.Label).Should().Equal("Length", "Material");
        fieldsOnCard.Select(field => field.Value).Should().Equal("48 in", "Wood");
    }

    [Fact]
    public async Task BuildBookAsync_ShouldStoreFallbackPhoto_WhenPartHasNoImage()
    {
        var service = CreateService(
            CreateDunnageServiceMock([CreateType(1, "Pallets")], [CreatePart(1, "PLT-001", 1, "Pallets")])
        );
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

        result.IsSuccess.Should().BeTrue(result.ErrorMessage);
        var book = Book(result.Data!);
        book.FallbackPhoto.Should().NotBeNull().And.NotBeEmpty();
        var card = book.Sections[0].Cards[0];
        card.Photo.Should().BeNull();
        card.PhotoAttached.Should().BeFalse();
    }

    [Fact]
    public async Task BuildBookAsync_ShouldSnapshotSharedRootImage_WhenCachedCopyIsStale()
    {
        var sharedRoot = Path.Combine(Path.GetTempPath(), $"dunnage-book-shared-{Guid.NewGuid():N}");
        var cacheRoot = Path.Combine(Path.GetTempPath(), $"dunnage-book-cache-{Guid.NewGuid():N}");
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

            var service = CreateService(
                CreateDunnageServiceMock([CreateType(1, "Pallets")], [CreatePart(1, "PLT-001", 1, "Pallets")])
            );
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

            result.IsSuccess.Should().BeTrue(result.ErrorMessage);
            var photo = Book(result.Data!).Sections[0].Cards[0].Photo;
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
