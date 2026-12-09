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
/// The material availability board, its incoming-material dialog and its work-order dialog each hand a
/// table document to the launcher, and none of them opens a browser or writes a temporary file
/// (FR-001, FR-002, FR-017).
/// </summary>
public sealed class ViewModel_Tool_MaterialAvailabilityBoardPrintTests
{
    [Fact]
    public async Task PrintAsync_ShouldHandATableDocumentToTheLauncher_WhenTheBoardHasCards()
    {
        var (launcher, seen) = Capturing();

        var viewModel = Create(launcher);
        LoadCards(viewModel);

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().ContainSingle("the board's print goes through the one preview");
        seen[0].Document.Kind.Should().Be(Enum_PrintDocumentKind.Table);

        // The strip holds the request it sent, so Print again re-sends this document (FR-057, FR-059).
        viewModel.PrintControl.HasResult.Should().BeTrue();
        viewModel
            .PrintControl.PrintAgainVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Visible);
        seen[0]
            .Document.Blocks!.Select(block => block.Text ?? string.Empty)
            .Should()
            .Contain(text => text.Contains("TEST-PART-1"));
    }

    [Fact]
    public async Task PrintAsync_ShouldWriteNoHtmlFileAndStartNoBrowser_WhenTheBoardPrints()
    {
        var before = HtmlFilesInTemp();
        var (launcher, seen) = Capturing();

        var viewModel = Create(launcher);
        LoadCards(viewModel);

        await viewModel.PrintCommand.ExecuteAsync(null);

        HtmlFilesInTemp()
            .Should()
            .BeEquivalentTo(before, "nothing is written to disk to reach a browser");
        seen.Should().ContainSingle();
    }

    [Fact]
    public void FormatTransactionSheetForPrintAsync_ShouldAskForLandscape_WhenTheSheetCannotHoldItsColumnsInPortrait()
    {
        // Thirteen columns, eight of them blank for the operator to write into, so the sheet reads best
        // sideways. A saved setup still wins (FR-007).
        var sheet = MTM_Receiving_Application.Module_ShipRec_Tools.Helpers.Helper_Tool_MaterialAvailabilityPrintDocument.CreateTransactionSheet(
            [Card()],
            "TEST-LOC-1",
            null,
            "today",
            card => card.SearchLocationId
        );

        sheet.PreferLandscape.Should().BeTrue();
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
        var (launcher, seen) = Capturing();

        var viewModel = Create(launcher);

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().BeEmpty();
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

    private static HashSet<string> HtmlFilesInTemp() =>
        Directory
            .EnumerateFiles(Path.GetTempPath(), "*.html", SearchOption.TopDirectoryOnly)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Puts a card on the board without going through the search, which is another test's job.</summary>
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
        Mock<IService_SharedPrintPreviewLauncher> launcher
    )
    {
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
            new Mock<IService_Tool_MaterialAvailabilityBoard>().Object,
            new Mock<IService_ShipRecToolsSettings>().Object,
            locationRange.Object,
            new Mock<IService_AppSettings>().Object,
            new Mock<IService_ReceivingSettings>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            launcher.Object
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
