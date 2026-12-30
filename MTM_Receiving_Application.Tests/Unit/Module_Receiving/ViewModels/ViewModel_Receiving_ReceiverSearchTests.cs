using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// FR-009: the search box filters on a contains match of any readable receiver column, clearing it
/// restores the whole list at page one, and a search that matches nothing reads as empty rather
/// than broken.
/// </summary>
public sealed class ViewModel_Receiving_ReceiverSearchTests
{
    [Fact]
    public async Task SearchText_ShouldNarrowToContainingReceiverNumbers_WhenDigitsAreTyped()
    {
        var viewModel = await CreateLoadedViewModelAsync();

        viewModel.SearchText = "7100";
        await Task.Delay(25);

        viewModel
            .Rows.Should()
            .OnlyContain(row => row.ReceiverNumber.Contains("7100", StringComparison.Ordinal));
        viewModel.Rows.Should().NotBeEmpty();
        viewModel
            .Rows.Should()
            .NotContain(row => row.ReceiverNumber.Contains("8200", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SearchText_ShouldMatchAnywhereInTheNumber_WhenTheTermIsNotAPrefix()
    {
        var viewModel = await CreateLoadedViewModelAsync();

        viewModel.SearchText = "71003";
        await Task.Delay(25);

        viewModel.Rows.Should().NotBeEmpty();
        viewModel.Rows.Should().OnlyContain(row => row.ReceiverNumber.Contains("71003"));
    }

    [Fact]
    public async Task SearchText_ShouldRestoreTheWholeListAtPageOne_WhenItIsCleared()
    {
        var viewModel = await CreateLoadedViewModelAsync();
        viewModel.PageSize = 25;
        viewModel.GoToNextPageCommand.Execute(null);
        viewModel.GoToNextPageCommand.Execute(null);

        viewModel
            .CurrentPage.Should()
            .Be(3, "two forward pages from the first puts the list on the third");

        viewModel.SearchText = "7100";
        await Task.Delay(25);

        viewModel
            .CurrentPage.Should()
            .Be(1, "a search starts the results over at the first page");

        viewModel.SearchText = string.Empty;
        await Task.Delay(25);

        viewModel.TotalItems.Should().Be(120);
        viewModel.CurrentPage.Should().Be(1);
        viewModel.Rows.Should().HaveCount(25);
        viewModel.IsEmpty.Should().BeFalse();
    }

    [Fact]
    public async Task SearchText_ShouldShowTheEmptyMessageNotAnError_WhenNothingMatches()
    {
        var viewModel = await CreateLoadedViewModelAsync();

        viewModel.SearchText = "TEST-NO-SUCH-RECEIVER";
        await Task.Delay(25);

        viewModel.Rows.Should().BeEmpty();
        viewModel
            .IsEmpty.Should()
            .BeTrue("a search that matches nothing is an empty result, not a source failure");
        viewModel.IsFailed.Should().BeFalse();
        viewModel.ErrorMessage.Should().BeEmpty();
    }

    [Fact]
    public async Task TotalItems_ShouldFollowTheFilteredCount_WhenASearchIsNarrowing()
    {
        var viewModel = await CreateLoadedViewModelAsync();
        viewModel.TotalItems.Should().Be(120);

        viewModel.SearchText = "7100";
        await Task.Delay(25);

        viewModel
            .TotalItems.Should()
            .Be(60, "the pager counts the rows the search left, not the whole window");
        viewModel.TotalPages.Should().Be(2);
    }

    [Theory]
    [InlineData("TEST-DESC")]
    [InlineData("12/11/2026")]
    [InlineData("2026-12-11")]
    [InlineData("LBS")]
    [InlineData("TEST-WH")]
    [InlineData("TEST-PO-9")]
    [InlineData("TEST-VENDOR")]
    [InlineData("TEST-LOC")]
    [InlineData("4242")]
    [InlineData("99")]
    [InlineData("7")]
    [InlineData("TEST-AVG")]
    [InlineData("TEST-PKGTYPE")]
    [InlineData("~3 PKGS")]
    public async Task SearchText_ShouldMatchReadableColumn_WhenTheTermIsInThatColumn(string term)
    {
        var viewModel = await CreateCustomViewModelAsync(
            [
                new Model_InforVisualReceiverRow
                {
                    ReceiverNumber = "TEST-RCV-ALPHA",
                    ReceivedDate = new DateTime(2026, 12, 11),
                    PONumber = "TEST-PO-9",
                    POLineNumber = "3",
                    PartNumber = "TEST-PART-ALPHA",
                    PartDescription = "TEST-DESC hidden description",
                    UnitOfMeasure = "LBS",
                    VendorName = "TEST-VENDOR Metals",
                    Warehouse = "TEST-WH",
                    LocationReceivedTo = "TEST-LOC-01",
                    QtyReceived = 4242m,
                    QtyOrdered = 99m,
                    QtyRemaining = 7m,
                    AveragePerPackageDisplay = "TEST-AVG 25 LB",
                    EstimatedRemainingDisplay = "~3 PKGS",
                    ExpectedPackageTypeName = "TEST-PKGTYPE",
                },
                new Model_InforVisualReceiverRow
                {
                    ReceiverNumber = "TEST-RCV-BETA",
                    ReceivedDate = new DateTime(2026, 12, 10),
                    PONumber = "OTHER-PO",
                    POLineNumber = "4",
                    PartNumber = "TEST-PART-BETA",
                    PartDescription = "Other description",
                    UnitOfMeasure = "EA",
                    VendorName = "Other Vendor",
                    Warehouse = "OTHER-WH",
                    LocationReceivedTo = "OTHER-LOC",
                    QtyReceived = 1234m,
                    QtyOrdered = 500m,
                    QtyRemaining = 0m,
                },
            ]
        );

        viewModel.SearchText = term;
        await Task.Delay(25);

        viewModel
            .Rows.Should()
            .ContainSingle()
            .Which.ReceiverNumber.Should()
            .Be("TEST-RCV-ALPHA");
    }

    [Fact]
    public async Task SearchText_ShouldMatchTheReceivedDate_WhenTheMonthAndDayAreSingleDigits()
    {
        var viewModel = await CreateCustomViewModelAsync(
            [
                new Model_InforVisualReceiverRow
                {
                    ReceiverNumber = "TEST-RCV-DATE",
                    ReceivedDate = new DateTime(2026, 1, 5),
                    PartNumber = "TEST-PART-DATE",
                },
                new Model_InforVisualReceiverRow
                {
                    ReceiverNumber = "TEST-RCV-OTHER",
                    ReceivedDate = new DateTime(2026, 2, 10),
                    PartNumber = "TEST-PART-OTHER",
                },
            ]
        );

        viewModel.SearchText = "1/5/2026";
        await Task.Delay(25);

        viewModel
            .Rows.Should()
            .ContainSingle()
            .Which.ReceiverNumber.Should()
            .Be("TEST-RCV-DATE");
    }

    private static async Task<ViewModel_Receiving_ReceiverSelection> CreateLoadedViewModelAsync() =>
        await CreateCustomViewModelAsync(CreateSampleRows());

    private static async Task<ViewModel_Receiving_ReceiverSelection> CreateCustomViewModelAsync(
        List<Model_InforVisualReceiverRow> rows
    )
    {
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow
            .SetupGet(service => service.CurrentStep)
            .Returns(Enum_ReceivingWorkflowStep.ReceiverSelection);

        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetRecentReceiversAsync(It.IsAny<int>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(rows));

        var receivingSettings = new Mock<IService_ReceivingSettings>();
        receivingSettings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);
        receivingSettings
            .Setup(service => service.GetIntAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(50);

        var viewModel = new ViewModel_Receiving_ReceiverSelection(
            workflow.Object,
            inforVisual.Object,
            new Service_Pagination(),
            receivingSettings.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );

        await Task.Delay(25);
        return viewModel;
    }

    private static List<Model_InforVisualReceiverRow> CreateSampleRows()
    {
        var rows = new List<Model_InforVisualReceiverRow>();

        for (var index = 0; index < 60; index++)
        {
            rows.Add(
                new Model_InforVisualReceiverRow
                {
                    ReceiverNumber = $"TEST-7100{index:D2}",
                    PartNumber = $"TEST-PART-71{index:D2}",
                }
            );
        }

        for (var index = 0; index < 60; index++)
        {
            rows.Add(
                new Model_InforVisualReceiverRow
                {
                    ReceiverNumber = $"TEST-8200{index:D2}",
                    PartNumber = $"TEST-PART-82{index:D2}",
                }
            );
        }

        return rows
            .OrderByDescending(row => row.ReceiverNumber, StringComparer.Ordinal)
            .ToList();
    }
}
