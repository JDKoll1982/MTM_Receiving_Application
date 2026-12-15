using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Settings.Dunnage.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Dunnage.ViewModels;

public sealed class ViewModel_Settings_Dunnage_WaitlistNamesTests
{
    private const string Category = "Coil Rack";
    private const string PartId = "PART-A";

    [Fact]
    public async Task SearchText_ShouldFilterAcrossCategoryPartAndWaitlistName_WhenGivenATerm()
    {
        var viewModel = CreateViewModel(SampleParts());
        await WaitForLoadAsync(viewModel);

        viewModel.SearchText = "coil";
        viewModel.FilteredRows.Should().ContainSingle().Which.PartId.Should().Be(PartId);

        viewModel.SearchText = "pallet";
        viewModel.FilteredRows.Should().ContainSingle().Which.PartId.Should().Be("PART-B");

        viewModel.SearchText = "special name";
        viewModel.FilteredRows.Should().ContainSingle().Which.PartId.Should().Be("PART-C");
    }

    [Fact]
    public async Task SearchText_ShouldRequireEveryTerm_WhenSeparatorUsed()
    {
        var searchTokens = new Mock<IService_SearchTokenService>();
        searchTokens.SetupGet(service => service.Delimiter).Returns('§');
        var viewModel = CreateViewModel(CreateServiceMock(SampleParts()), searchTokens.Object);
        await WaitForLoadAsync(viewModel);

        viewModel.SearchText = "Pallet§PART-B";
        viewModel.FilteredRows.Should().ContainSingle().Which.PartId.Should().Be("PART-B");

        viewModel.SearchText = "Pallet§PART-A";
        viewModel.FilteredRows.Should().BeEmpty();
    }

    [Fact]
    public async Task CheckCategory_ShouldCheckEveryPartInThatCategory_WhenRowIsGiven()
    {
        var parts = (Model_DunnagePart[])[
            new() { Id = 1, PartId = "PART-A", DunnageTypeName = "Pallet" },
            new() { Id = 2, PartId = "PART-B", DunnageTypeName = "Pallet" },
            new() { Id = 3, PartId = "PART-C", DunnageTypeName = "Cart" },
        ];
        var viewModel = CreateViewModel(parts);
        await WaitForLoadAsync(viewModel);

        viewModel.ContextRow = viewModel.Rows.Single(row => row.PartId == "PART-A");
        viewModel.CheckCategoryCommand.Execute(null);

        viewModel
            .Rows.Where(row => row.Category == "Pallet")
            .Should()
            .OnlyContain(row => row.WaitlistItem);
        viewModel.Rows.Single(row => row.PartId == "PART-C").WaitlistItem.Should().BeFalse();
    }

    [Fact]
    public async Task HideCategory_ShouldExcludeThatCategory_WhenItIsHidden()
    {
        var viewModel = CreateViewModel(SampleParts());
        await WaitForLoadAsync(viewModel);

        var pallet = viewModel.Rows.Single(row => row.PartId == "PART-B");
        viewModel.HideCategoryCommand.Execute(pallet);

        viewModel
            .FilteredRows.Select(row => row.PartId)
            .Should()
            .BeEquivalentTo(PartId, "PART-C");
        viewModel.HasActiveFilters.Should().BeTrue();

        viewModel.ClearFiltersCommand.Execute(null);

        viewModel.FilteredRows.Should().HaveCount(3);
        viewModel.HasActiveFilters.Should().BeFalse();
    }

    [Fact]
    public async Task ShowOnlyCategory_ShouldKeepOnlyThatCategory_WhenRowIsGiven()
    {
        var viewModel = CreateViewModel(SampleParts());
        await WaitForLoadAsync(viewModel);
        viewModel.SearchText = "special";

        var cart = viewModel.Rows.Single(row => row.PartId == "PART-C");
        viewModel.ShowOnlyCategoryCommand.Execute(cart);

        viewModel.SearchText.Should().BeEmpty("showing a whole category clears the text search");
        viewModel.FilteredRows.Should().ContainSingle().Which.PartId.Should().Be("PART-C");
    }

    [Fact]
    public async Task WaitlistItemsOnly_ShouldShowOnlyCheckedRows_WhenEnabled()
    {
        var viewModel = CreateViewModel(SampleParts());
        await WaitForLoadAsync(viewModel);

        viewModel.WaitlistItemsOnly = true;

        viewModel
            .FilteredRows.Select(row => row.PartId)
            .Should()
            .BeEquivalentTo(PartId, "PART-C");
        viewModel.ActiveFilterSummary.Should().Contain("Waitlist items only");
    }

    [Fact]
    public async Task CheckAllVisible_ShouldOnlyCheckVisibleRows_WhenCategoryIsHidden()
    {
        var parts = (Model_DunnagePart[])[
            new() { Id = 1, PartId = "PART-A", DunnageTypeName = "Pallet" },
            new() { Id = 2, PartId = "PART-B", DunnageTypeName = "Pallet" },
            new() { Id = 3, PartId = "PART-C", DunnageTypeName = "Cart" },
        ];
        var viewModel = CreateViewModel(parts);
        await WaitForLoadAsync(viewModel);

        var cart = viewModel.Rows.Single(row => row.PartId == "PART-C");
        viewModel.HideCategoryCommand.Execute(cart);
        viewModel.CheckAllVisibleCommand.Execute(null);

        viewModel.Rows.Single(row => row.PartId == "PART-A").WaitlistItem.Should().BeTrue();
        viewModel.Rows.Single(row => row.PartId == "PART-B").WaitlistItem.Should().BeTrue();
        viewModel.Rows.Single(row => row.PartId == "PART-C").WaitlistItem.Should().BeFalse();
    }

    [Fact]
    public async Task SaveAsync_ShouldSendOnlyChangedRows_WhenARowIsEdited()
    {
        var service = CreateServiceMock(SampleParts());
        List<Model_DunnagePart>? captured = null;
        service
            .Setup(dunnage => dunnage.SaveWaitlistNamesAsync(It.IsAny<IReadOnlyList<Model_DunnagePart>>()))
            .Callback<IReadOnlyList<Model_DunnagePart>>(changes => captured = changes.ToList())
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service);
        await WaitForLoadAsync(viewModel);

        var row = viewModel.Rows.Single(item => item.PartId == "PART-B");
        row.WaitlistItem = true;
        row.WaitlistName = "Pallet";
        await viewModel.SaveCommand.ExecuteAsync(null);

        captured.Should().ContainSingle();
        captured![0].Id.Should().Be(2);
        captured[0].WaitlistItem.Should().BeTrue();
        captured[0].WaitlistName.Should().Be("Pallet");
        viewModel.StatusMessage.Should().Contain("saved");
    }

    [Fact]
    public async Task SaveAsync_ShouldReportFailure_WhenTheServiceRejectsTheChanges()
    {
        var service = CreateServiceMock(SampleParts());
        service
            .Setup(dunnage => dunnage.SaveWaitlistNamesAsync(It.IsAny<IReadOnlyList<Model_DunnagePart>>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Failure("Waitlist Name is required."));
        var viewModel = CreateViewModel(service);
        await WaitForLoadAsync(viewModel);

        var row = viewModel.Rows.Single(item => item.PartId == "PART-B");
        row.WaitlistItem = true;
        await viewModel.SaveCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Be("Waitlist Name is required.");
    }

    private static Model_DunnagePart[] SampleParts() =>
        (Model_DunnagePart[])[
            new()
            {
                Id = 1,
                PartId = PartId,
                DunnageTypeName = Category,
                WaitlistItem = true,
                WaitlistName = "Coil",
            },
            new()
            {
                Id = 2,
                PartId = "PART-B",
                DunnageTypeName = "Pallet",
                WaitlistItem = false,
                WaitlistName = string.Empty,
            },
            new()
            {
                Id = 3,
                PartId = "PART-C",
                DunnageTypeName = "Cart",
                WaitlistItem = true,
                WaitlistName = "Special Name",
            },
        ];

    private static Mock<IService_MySQL_Dunnage> CreateServiceMock(
        IEnumerable<Model_DunnagePart> parts
    )
    {
        var service = new Mock<IService_MySQL_Dunnage>();
        service
            .Setup(dunnage => dunnage.GetAllPartsAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_DunnagePart>(parts)
                )
            );
        return service;
    }

    private static ViewModel_Settings_Dunnage_WaitlistNames CreateViewModel(
        Mock<IService_MySQL_Dunnage> service,
        IService_SearchTokenService? searchTokens = null
    ) =>
        new(
            service.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            searchTokens
        );

    private static ViewModel_Settings_Dunnage_WaitlistNames CreateViewModel(
        IEnumerable<Model_DunnagePart> parts
    ) => CreateViewModel(CreateServiceMock(parts));

    private static async Task WaitForLoadAsync(
        ViewModel_Settings_Dunnage_WaitlistNames viewModel
    )
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (viewModel.Rows.Count == 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        viewModel.Rows.Should().NotBeEmpty();
    }
}
