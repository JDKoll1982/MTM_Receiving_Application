using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.Helpers;

/// <summary>
/// The two documents the Stock &amp; Supply board prints: the write-in transaction sheet and the part
/// dossier. The tests pin what a reader of the paper depends on — the header that explains the page, the
/// totals that reconcile it, the signs on a net position, and the sentence that stands in for an empty list.
/// </summary>
public sealed class Helper_Tool_MaterialAvailabilityReportDocumentTests
{
    [Fact]
    public void PartDossier_ShouldStateTheNetPositionWithItsSign_WhenThePartIsShort()
    {
        var document = Helper_Tool_MaterialAvailabilityPartDossier.Create(
            [ShortPart()],
            "Location",
            "TEST-LOC-1",
            "002",
            "30",
            new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero)
        );

        var text = Texts(document);

        text.Should().Contain("Stock & Supply Report");
        document
            .Blocks!.SelectMany(block => block.Rows ?? [])
            .Should()
            .Contain(
                row => row[0] == "NET (OH + IN − RUNS)" && row[1] == "−19",
                "a short position is labelled with its formula and carries a true minus sign"
            );
        text.Should().Contain(value => value.Contains("Printed 2026-12-10 08:30"));
    }

    [Fact]
    public void PartDossier_ShouldTotalEachTable_WhenThePartHasRows()
    {
        var document = Helper_Tool_MaterialAvailabilityPartDossier.Create(
            [ShortPart()],
            "Location",
            "TEST-LOC-1",
            "002",
            "30"
        );

        var rows = document.Blocks!.SelectMany(block => block.Rows ?? []).ToList();

        rows.Should().Contain(row => row[0] == "Total on hand" && row[1] == "20");
        rows.Should().Contain(row => row[0] == "Total inbound" && row[3] == "5");
        rows.Should().Contain(row => row[0] == "Total run demand" && row[4] == "44");
    }

    [Fact]
    public void PartDossier_ShouldStandInForAnEmptyList_WhenThePartHasNothingToShow()
    {
        var document = Helper_Tool_MaterialAvailabilityPartDossier.Create(
            [BarePart()],
            "Location",
            "TEST-LOC-1",
            "002",
            "30"
        );

        var text = Texts(document);

        text.Should().Contain("No on-hand locations.");
        text.Should().Contain("No open inbound supply.");
        text.Should().Contain("No associated runs.");
        document
            .Blocks!.SelectMany(block => block.Rows ?? [])
            .Should()
            .NotContain(row => row[0] == "Total on hand", "an empty list prints no total");
    }

    [Fact]
    public void TransactionSheet_ShouldLeaveSixWriteInLinesAndATotal_WhenTheSheetIsBuilt()
    {
        var document = Helper_Tool_MaterialAvailabilityTransactionSheet.Create(
            [ShortPart()],
            "RECV",
            null,
            "12/10/2026"
        );

        var text = Texts(document);

        text.Should().Contain("Material Availability Transaction Sheet");
        text.Should().Contain(value => value.Contains("Warehouse Location: RECV"));
        text.Should().Contain(value => value.Contains("Skids / Pkgs: —"), "an unknown count is never a zero");

        var grid = document.Blocks!.Last(block => block.Columns is not null);

        grid.Columns!.Select(column => column.Header).Should().Equal("Location", "Qty");
        grid.Rows!.Should().HaveCount(7);
        grid.Rows![6].Should().Equal("TOTAL", string.Empty);
    }

    private static IEnumerable<string> Texts(Model_PrintDocument document) =>
        document.Blocks!.Select(block => block.Text ?? string.Empty);

    [Fact]
    public void TransactionSheet_ShouldFillOnePagePerFourCards_WhenTheSheetHoldsTwelveParts()
    {
        var cards = Enumerable.Range(1, 12).Select(_ => ShortPart()).ToList();

        var document = Helper_Tool_MaterialAvailabilityTransactionSheet.BuildDocument(
            cards,
            "TEST-LOC-1",
            null,
            "Today"
        );

        document
            .Split("<section class=\"page")
            .Should()
            .HaveCount(4, "four cards fill a page, so twelve parts take three");
        document
            .Split("<article class=\"card")
            .Should()
            .HaveCount(1 + (3 * 4), "every page holds four card slots, empty ones included");
        document.Should().Contain("Page 3 of 3");
    }

    [Fact]
    public void PartDossier_ShouldStartEachPartOnItsOwnPage_WhenTheReportHoldsSeveralParts()
    {
        var cards = Enumerable.Range(1, 3).Select(_ => ShortPart()).ToList();

        var document = Helper_Tool_MaterialAvailabilityPartDossier.BuildDocument(
            cards,
            "Location",
            "TEST-LOC-1",
            "002",
            "30",
            new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero)
        );

        document
            .Split("<section class=\"page")
            .Should()
            .HaveCount(4, "a part is a page");
        document.Should().Contain("Page 3 of 3");
        document.Should().Contain("TEST-PART-1");
    }

    private static Model_Tool_MaterialAvailabilityCard ShortPart() =>
        new()
        {
            PartId = "TEST-PART-1",
            PartDescription = "TEST COIL 0.250 X 4.000",
            TotalPositiveQuantity = 20m,
            CurrentLocations =
            [
                new Model_Tool_MaterialAvailabilityLocation { LocationId = "A-01", Quantity = 12m },
                new Model_Tool_MaterialAvailabilityLocation { LocationId = "B-02", Quantity = 8m },
            ],
            IncomingRollup = new Model_Tool_MaterialAvailabilityRollup { RemainingQty = 5m },
            IncomingLines =
            [
                new Model_Tool_MaterialAvailabilityIncomingLine
                {
                    PONumber = "PO-10482",
                    POLineNumber = "1",
                    VendorName = "TEST VENDOR",
                    Date = new DateTime(2026, 12, 18),
                    RemainingQty = 5m,
                },
            ],
            AssociatedPartRuns =
            [
                new Model_Tool_MaterialAvailabilityAssociatedPartRun
                {
                    WorkOrderDisplay = "WO-1001",
                    AssociatedPartNumber = "TEST-PARENT-1",
                    WorkOrderStatus = "Released",
                    NextDueToRunDate = new DateTime(2026, 12, 15),
                    RequiredPartsQuantity = 44m,
                },
            ],
        };

    private static Model_Tool_MaterialAvailabilityCard BarePart() =>
        new() { PartId = "TEST-PART-2", PartDescription = string.Empty };
}
