using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Contracts.Lookup;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Lookup;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.ViewModels;

/// <summary>
/// The material availability board prints by handing an HTML report to the browser, while its two detail
/// dialogs hand a table document to the preview launcher.
/// </summary>
public sealed class ViewModel_Tool_MaterialAvailabilityBoardPrintTests
{
    [Fact]
    public async Task PrintAsync_ShouldHandTheReportHtmlToTheBrowser_WhenTheBoardHasCards()
    {
        var (launcher, _) = Capturing();
        var (printer, printed) = CapturingPrinter();

        var viewModel = Create(launcher, printer);
        LoadCards(viewModel);

        await viewModel.PrintCommand.ExecuteAsync(null);

        printed
            .Should()
            .ContainSingle("the board's print is one document handed to the browser");

        var (html, title) = printed[0];

        title.Should().Be("Stock & Supply Report");
        html.Should().Contain("TEST-PART-1", "the report names the part it was built from");
        html.Should().Contain("Page 1 of", "the document carries its own page numbering");
        viewModel.PrintControl.HasResult.Should().BeTrue("the strip reports what happened");
    }

    [Fact]
    public void FormatTransactionSheetForPrintAsync_ShouldReadInPortrait_WhenTheSheetLeavesSixWriteInLines()
    {
        // Two columns and six write-in lines per part, so the form reads upright on the clipboard the
        // operator carries. A saved setup still wins (FR-007).
        var sheet = MTM_Receiving_Application.Module_ShipRec_Tools.Helpers.Helper_Tool_MaterialAvailabilityPrintDocument.CreateTransactionSheet(
            [Card()],
            "TEST-LOC-1",
            null,
            "today",
            card => card.SearchLocationId
        );

        sheet.PreferLandscape.Should().BeNull("the sheet reads upright and leaves the setup alone");

        var grid = sheet.Blocks!.Last(block => block.Columns is not null);

        grid.Columns!.Select(column => column.Header)
            .Should()
            .Equal("Location", "Qty");
        grid.Rows!.Should().HaveCount(7, "six lines to write on and one total line");
        grid.Rows![6][0].Should().Be("TOTAL");
    }

    [Fact]
    public void Create_ShouldLeaveTheOrientationToThePrintType_WhenTheReportReadsFineEitherWay()
    {
        var report = MTM_Receiving_Application.Module_ShipRec_Tools.Helpers.Helper_Tool_MaterialAvailabilityPrintDocument.Create(
            [Card()],
            "Location",
            "TEST-LOC-1",
            "002",
            "30"
        );

        report.PreferLandscape.Should().BeNull("a document that does not care leaves the default alone");
    }

    [Fact]
    public async Task PrintAsync_ShouldHandATableDocumentToTheLauncher_WhenTheIncomingDialogPrints()
    {
        var before = HtmlFilesInTemp();
        var (launcher, seen) = Capturing();

        var dialog = new ViewModel_Dialog_MaterialAvailabilityIncomingDetails(
            Card(),
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            launcher.Object
        );

        await dialog.PrintCommand.ExecuteAsync(null);

        seen.Should().ContainSingle();
        seen[0].Document.Kind.Should().Be(Enum_PrintDocumentKind.Table);
        seen[0]
            .Document.Blocks!.Select(block => block.Text ?? string.Empty)
            .Should()
            .Contain(text => text.Contains("TEST-PART-1"));
        HtmlFilesInTemp().Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task PrintAsync_ShouldHandATableDocumentToTheLauncher_WhenTheWorkOrderDialogPrints()
    {
        var (launcher, seen) = Capturing();

        var dialog = new ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails(
            Run(),
            new Model_Tool_MaterialAvailabilityFieldSettings(),
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            launcher.Object
        );

        await dialog.PrintCommand.ExecuteAsync(null);

        seen.Should().ContainSingle();
        seen[0].Document.Kind.Should().Be(Enum_PrintDocumentKind.Table);
        seen[0].Document.Blocks.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task PrintAsync_ShouldReportThatNothingWasPrinted_WhenTheBoardHasNoCards()
    {
        var (launcher, _) = Capturing();
        var (printer, printed) = CapturingPrinter();

        var viewModel = Create(launcher, printer);

        await viewModel.PrintCommand.ExecuteAsync(null);

        printed.Should().BeEmpty();
    }

    /// <summary>A launcher that records every request and accepts every job.</summary>
    private static (
        Mock<IService_SharedPrintPreviewLauncher> Launcher,
        List<Model_PrintPreviewRequest> Seen
    ) Capturing()
    {
        var seen = new List<Model_PrintPreviewRequest>();

        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        return (launcher, seen);
    }

    /// <summary>A browser printer that records the document it was handed instead of opening a browser.</summary>
    private static (
        Mock<IService_SharedHtmlPrinter> Printer,
        List<(string Html, string Title)> Printed
    ) CapturingPrinter()
    {
        var printed = new List<(string Html, string Title)>();

        var printer = new Mock<IService_SharedHtmlPrinter>();
        printer
            .Setup(service =>
                service.PrintAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<System.Threading.CancellationToken>()
                )
            )
            .Callback<string, string, string, System.Threading.CancellationToken>(
                (html, title, _, _) => printed.Add((html, title))
            )
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        return (printer, printed);
    }

    private static HashSet<string> HtmlFilesInTemp() =>
        Directory
            .EnumerateFiles(Path.GetTempPath(), "*.html", SearchOption.TopDirectoryOnly)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Puts a card on the board without going through the search, which is another test's job.</summary>
    [Fact]
    public void PrintControl_ShouldStayDisabled_WhenTheBoardHasNoCards()
    {
        var (launcher, _) = Capturing();

        var viewModel = Create(launcher);

        viewModel.PrintControl.IsActionEnabled.Should().BeFalse("there is nothing to print yet");

        LoadCards(viewModel);

        viewModel
            .PrintControl.IsActionEnabled.Should()
            .BeTrue("a loaded card is something the board can print");
    }

    [Fact]
    public async Task PrintControl_ShouldAskWhatToPrintThenHandItToTheBrowser_WhenTheBoardPrints()
    {
        var (launcher, _) = Capturing();
        var (printer, printed) = CapturingPrinter();

        var viewModel = Create(launcher, printer);
        LoadCards(viewModel);

        var asked = 0;
        viewModel.SelectPrintModeAsync = () =>
        {
            asked++;
            return Task.FromResult<bool?>(true);
        };

        viewModel
            .PrintControl.Actions.Should()
            .ContainSingle("the board has one print button, and it prints rather than opening anything");

        await viewModel.PrintControl.RunAsync(viewModel.PrintControl.Actions[0].ActionKey);

        asked.Should().Be(1, "the operator is asked what to print before anything is sent");
        printed.Should().ContainSingle("the chosen sheet goes straight to the browser");
        printed[0].Title.Should().Be("Material Availability Transaction Sheet");
    }

    private static void LoadCards(ViewModel_Tool_MaterialAvailabilityBoard viewModel)
    {
        viewModel.SearchTerm = "TEST-LOC-1";
        viewModel.Cards = new System.Collections.ObjectModel.ObservableCollection<
            Model_Tool_MaterialAvailabilityCard
        >
        {
            Card(),
        };
    }

    private static ViewModel_Tool_MaterialAvailabilityBoard Create(
        Mock<IService_SharedPrintPreviewLauncher> launcher,
        Mock<IService_SharedHtmlPrinter>? printer = null
    )
    {
        var service = new Mock<IService_Tool_MaterialAvailabilityBoard>();
        service
            .Setup(boards =>
                boards.BuildTransactionSheetHtmlAsync(
                    It.IsAny<IReadOnlyList<Model_Tool_MaterialAvailabilityCard>>(),
                    It.IsAny<string>(),
                    It.IsAny<DateTime?>(),
                    It.IsAny<DateTime?>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success("<html><body>sheet</body></html>")
            );

        var locationRange = new Mock<IService_SharedLocationRange>();
        locationRange
            .Setup(range =>
                range.ResolveRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<System.Threading.CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_SharedLocationRangeResult
                    {
                        StartLocation = "TEST-LOC-1",
                        StopLocation = "TEST-LOC-1",
                        Locations = ["TEST-LOC-1"],
                    }
                )
            );

        return new ViewModel_Tool_MaterialAvailabilityBoard(
            service.Object,
            new Mock<IService_ShipRecToolsSettings>().Object,
            locationRange.Object,
            new Mock<IService_AppSettings>().Object,
            new Mock<IService_ReceivingSettings>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            launcher.Object,
            (printer ?? new Mock<IService_SharedHtmlPrinter>()).Object
        );
    }

    private static Model_Tool_MaterialAvailabilityCard Card() =>
        new()
        {
            PartId = "TEST-PART-1",
            PartDescription = "TEST-Coil, 12 gauge",
            SearchLocationId = "TEST-LOC-1",
            QuantityInSearchLocation = 1200m,
            TotalPositiveQuantity = 2400m,
            CurrentLocations =
            [
                new Model_Tool_MaterialAvailabilityLocation
                {
                    LocationId = "TEST-LOC-1",
                    Quantity = 1200m,
                },
            ],
            IncomingLines =
            [
                new Model_Tool_MaterialAvailabilityIncomingLine
                {
                    PONumber = "TEST-PO-1",
                    POLineNumber = "1",
                    VendorName = "TEST-Facil",
                    DateLabel = "2026-12-10",
                    DeliveryConfidence = "Confirmed",
                    OrderedQty = 2000m,
                    ReceivedQty = 0m,
                },
            ],
        };

    private static Model_Tool_MaterialAvailabilityAssociatedPartRun Run() =>
        new()
        {
            AssociatedPartNumber = "TEST-ASSY-1",
            AssociatedPartDescription = "TEST-Weld assembly",
            ComponentPartNumber = "TEST-PART-1",
            NextDueToRunDate = new DateTime(2026, 12, 12),
        };
}
