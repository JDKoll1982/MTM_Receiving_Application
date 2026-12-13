using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Helpers;
using MTM_Receiving_Application.Module_Reporting.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reporting.ViewModels;

/// <summary>
/// The end-of-day report keeps its saved PDF and gains the shared preview for its pages, with its stored
/// photos printed small enough that a day's activity does not turn into a ream (FR-002, FR-051).
/// </summary>
public sealed class ViewModel_Reporting_MainPreviewTests
{
    private static readonly RectangleF s_page = new(0f, 0f, 215.9f, 279.4f);

    [Fact]
    public void Create_ShouldPutOneSectionPerArea_WhenTheReportIsBuilt()
    {
        var document = Helper_ReportingPrintDocument.Create("End of Day Report for Dec 8", Sections(2, 3).ToList());

        var texts = document.Blocks!.Select(block => block.Text ?? string.Empty).ToList();

        texts.Should().Contain("End of Day Report for Dec 8");
        texts.Should().Contain(text => text.StartsWith("Receiving Activity", StringComparison.Ordinal));
        texts.Should().Contain(text => text.StartsWith("Dunnage Activity", StringComparison.Ordinal));
    }

    [Fact]
    public void Create_ShouldKeepThePageCountProportionalToThePhotos_WhenTheReportHoldsManyRows()
    {
        var sections = Sections(1, 24).ToList();
        var document = Helper_ReportingPrintDocument.Create("Report", sections);

        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            new Model_PrintOptions(),
            s_page
        );

        // 24 rows make one table page; the photos add a bounded number of pages, not one per row.
        plan.Count.Should().BeLessThan(24);
        plan.Count.Should().BeGreaterThan(1);
    }

    [Fact]
    public void Create_ShouldSayWhenAnAreaRecordedNothing_WhenItHasNoRows()
    {
        var document = Helper_ReportingPrintDocument.Create(
            "Report",
            (Model_ReportSection[])[new Model_ReportSection { ModuleName = "Volvo", Title = "Volvo Activity" }]
        );

        document
            .Blocks!.Select(block => block.Text ?? string.Empty)
            .Should()
            .Contain("Nothing was recorded for this area.");
    }

    [Fact]
    public async Task PrintReportAsync_ShouldHandTheReportToTheLauncher_WhenItIsPrinted()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = Create(launcher);
        viewModel.PreviewSections = new ObservableCollection<Model_ReportSection>(Sections(1, 2).ToList());

        await viewModel.PrintReportCommand.ExecuteAsync(null);

        seen.Should().ContainSingle();
        seen[0].Document.Kind.Should().Be(Enum_PrintDocumentKind.Table);
        seen[0].Document.Title.Should().Contain("End of Day Report");

        // The strip holds the request it sent, so Print again re-sends this report (FR-057, FR-059).
        viewModel.PrintControl.HasResult.Should().BeTrue();
        viewModel
            .PrintControl.PrintAgainVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Visible);
    }

    [Fact]
    public async Task PrintReportAsync_ShouldSendNothing_WhenThereIsNoReport()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = Create(launcher);

        await viewModel.PrintReportCommand.ExecuteAsync(null);

        seen.Should().BeEmpty("there is nothing to print");
    }

    private static IEnumerable<Model_ReportSection> Sections(int sectionCount, int rowsPerSection)
    {
        var names = new[] { "Receiving", "Dunnage", "Volvo", "Reconciliation" };

        for (var index = 0; index < sectionCount; index++)
        {
            var rows = new ObservableCollection<Model_ReportRow>(
                Enumerable
                    .Range(1, rowsPerSection)
                    .Select(row => new Model_ReportRow
                    {
                        Id = $"TEST-{index}-{row}",
                        PartNumber = $"TEST-PART-{row:00}",
                        PartDescription = "TEST-Coil",
                        Quantity = row * 10m,
                        WeightLbs = row * 2m,
                        HeatLotNumber = "TEST-LOT",
                        TransactionDate = new DateTime(2026, 12, 8),
                        EmployeeNumber = "6229",
                    })
            );

            yield return new Model_ReportSection
            {
                ModuleName = names[index % names.Length],
                Title = $"{names[index % names.Length]} Activity for Dec 8",
                Rows = rows,
            };
        }
    }

    private static ViewModel_Reporting_Main Create(
        Mock<IService_SharedPrintPreviewLauncher> launcher
    ) =>
        new(
            new Mock<IService_Reporting>().Object,
            new Mock<IService_ReportingClipboard>().Object,
            new Mock<IService_ReportingRecipientSettings>().Object,
            new Mock<IService_ReportingSettings>().Object,
            new Mock<IService_ReportingOutput>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            launcher.Object
        );
}
