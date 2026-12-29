using System;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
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
        var document = Helper_Tool_MaterialAvailabilityPartDossier.BuildDocument(
            (Model_Tool_MaterialAvailabilityCard[])[ShortPart()],
            "Location",
            "TEST-LOC-1",
            "002",
            "30",
            new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero)
        );

        document.Should().Contain("<h1>Stock & Supply Report</h1>");
        document
            .Should()
            .Contain("NET (OH + IN − RUNS)", "a short position is labelled with its formula");
        document.Should().Contain("−19", "a short position carries a true minus sign");
        document.Should().Contain("Printed 2026-12-10 08:30");
    }

    [Fact]
    public void PartDossier_ShouldTotalEachTable_WhenThePartHasRows()
    {
        var document = Helper_Tool_MaterialAvailabilityPartDossier.BuildDocument(
            (Model_Tool_MaterialAvailabilityCard[])[ShortPart()],
            "Location",
            "TEST-LOC-1",
            "002",
            "30"
        );

        document.Should().Contain("Total on hand</td><td class=\"num tot\">20</td>");
        document.Should().Contain("Total inbound</td><td class=\"num tot\">5</td>");
        document.Should().Contain("Total run demand</td><td class=\"num tot\">44</td>");
    }

    [Fact]
    public void PartDossier_ShouldStandInForAnEmptyList_WhenThePartHasNothingToShow()
    {
        var document = Helper_Tool_MaterialAvailabilityPartDossier.BuildDocument(
            (Model_Tool_MaterialAvailabilityCard[])[BarePart()],
            "Location",
            "TEST-LOC-1",
            "002",
            "30"
        );

        document.Should().Contain("No on-hand locations.");
        document.Should().Contain("No open inbound supply.");
        document.Should().Contain("No associated runs.");
        document.Should().NotContain("Total on hand", "an empty list prints no total");
    }

    [Fact]
    public void TransactionSheet_ShouldReadInPortrait_WhenTheSheetLeavesSixWriteInLines()
    {
        var document = Helper_Tool_MaterialAvailabilityTransactionSheet.BuildDocument(
            (Model_Tool_MaterialAvailabilityCard[])[ShortPart()],
            "RECV",
            null,
            "12/10/2026"
        );

        document.Should().Contain("Material Availability Transaction Sheet");
        document.Should().Contain("Warehouse Location: RECV");
        document.Should().Contain("Skids / Pkgs", "the card names the count it leaves blank");
        document.Should().Contain("@page{size:8.5in 11in", "the sheet reads upright on a clipboard");
        document
            .Should()
            .Contain(
                "grid-template-columns:repeat(2,minmax(0,1fr))",
                "the parts are laid out in two columns"
            );
        document.Split("<div class=\"loc").Should().HaveCount(7, "six lines to write on");
        document.Should().Contain("<div class=\"total\">Total</div>");
    }

    [Fact]
    public void TransactionSheet_ShouldFillOnePagePerEightCards_WhenTheSheetHoldsTwelveParts()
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
            .HaveCount(3, "eight cards fill a page, so twelve parts take two");
        document
            .Split("<article class=\"card")
            .Should()
            .HaveCount(1 + (2 * 8), "every page holds eight card slots, empty ones included");
        document.Should().Contain("Page 2 of 2");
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

    [Fact]
    public void LotMarkingReportHtml_ShouldRenderOnlyVisibleColumns_WhenAColumnIsHidden()
    {
        var rows = new[]
        {
            new Model_Tool_LotMarking
            {
                HeatNumber = "TEST-HEAT-1",
                ShapeCode = "Circle",
                ColorCode = "Blue",
                SupplierName = "TEST-SUPPLIER",
                PartsText = "TEST-PART-1",
                LineCount = 3,
                LastLineDate = new DateTime(2026, 5, 6),
            },
        };

        var document = Helper_Tool_LotMarkingReportHtml.BuildDocument(
            rows,
            Model_Tool_LotMarkingColumnCatalog.DefaultVisibleKeys.Where(key =>
                key != Model_Tool_LotMarkingColumnCatalog.Skids
            ),
            (string[])["Dates: 2026-05-01 to 2026-05-31"]
        );

        document.Should().Contain("<h1>Heat / Lot Markings</h1>");
        document.Should().Contain("Dates: 2026-05-01 to 2026-05-31");
        document.Should().Contain("<th>Last received</th>");
        document.Should().NotContain("<th>Skids</th>");
        document.Should().Contain("TEST-HEAT-1");
        document.Should().Contain("@page{size:letter");
    }

    [Fact]
    public void LotMarkingReportHtml_ShouldHtmlEncodeCellValues_WhenAValueContainsMarkup()
    {
        var rows = new[]
        {
            new Model_Tool_LotMarking
            {
                HeatNumber = "TEST-HEAT-<1>&",
                ShapeCode = "Circle",
            },
        };

        var document = Helper_Tool_LotMarkingReportHtml.BuildDocument(
            rows,
            (string[])[Model_Tool_LotMarkingColumnCatalog.Heat],
            Array.Empty<string>()
        );

        document.Should().Contain("TEST-HEAT-&lt;1&gt;&amp;");
        document.Should().NotContain("TEST-HEAT-<1>&");
    }

    [Fact]
    public void LotMarkingReportHtml_ShouldUseTransparentLogoAndMonochromeShapes_WhenBuilt()
    {
        var rows = new[]
        {
            new Model_Tool_LotMarking
            {
                HeatNumber = "TEST-HEAT-1",
                ShapeCode = "⭐",
            },
        };

        var document = Helper_Tool_LotMarkingReportHtml.BuildDocument(
            rows,
            (string[])[
                Model_Tool_LotMarkingColumnCatalog.Shape,
                Model_Tool_LotMarkingColumnCatalog.Heat,
            ],
            (string[])["Printed: TEST-DATE"]
        );

        document.Should().Contain("<img class=\"logo\"");
        document.Should().Contain("<img class=\"footer-logo\"");
        document.Should().NotContain("ShipRec Tools");
        document.Should().NotContain("Heat and lot markings ledger");
        document.Should().Contain("<td class=\"shape\">");
        document.Should().Contain("filter:grayscale(1)");
    }

    [Fact]
    public void LotMarkingReportHtml_ShouldApplyTheMonochromeFilterToTheGlyph_WhenTheShapeCellRenders()
    {
        var rows = new[]
        {
            new Model_Tool_LotMarking
            {
                HeatNumber = "TEST-HEAT-1",
                ShapeCode = "Circle",
            },
        };

        var document = Helper_Tool_LotMarkingReportHtml.BuildDocument(
            rows,
            (string[])[Model_Tool_LotMarkingColumnCatalog.Shape],
            Array.Empty<string>()
        );

        document
            .Should()
            .Contain("<td class=\"shape\"><span class=\"shape-glyph\">Circle</span></td>");
        document
            .Should()
            .Contain(".report-table .shape-glyph{filter:grayscale(1) brightness(0)}");
        document
            .Should()
            .NotContain(
                ".report-table .shape{font-family:'Segoe UI Symbol','Segoe UI',sans-serif;font-variant-emoji:text;filter",
                "the filter must not blacken the alternating row background"
            );
    }

    [Fact]
    public void LotMarkingReportHtml_ShouldStartANewPageAfterTwentyTwoRows_WhenTheReportHasMoreRows()
    {
        var rows = Enumerable
            .Range(1, 25)
            .Select(index => new Model_Tool_LotMarking
            {
                HeatNumber = $"TEST-HEAT-{index}",
                ShapeCode = "Circle",
            })
            .ToList();

        var document = Helper_Tool_LotMarkingReportHtml.BuildDocument(
            rows,
            (string[])[Model_Tool_LotMarkingColumnCatalog.Heat],
            (string[])["Printed: TEST-DATE"]
        );

        document
            .Split("<section class=\"page\">")
            .Should()
            .HaveCount(3, "twenty-two rows fill a page, so twenty-five rows take two pages");
        document.Split("<tbody>").Should().HaveCount(3, "each page owns its table body");
        document
            .Should()
            .NotContain(
                "position:fixed",
                "a fixed footer would cover the last row of the page"
            );
        document.Should().Contain("height:11in");
        document
            .IndexOf("TEST-HEAT-20", StringComparison.Ordinal)
            .Should()
            .BeLessThan(document.IndexOf("TEST-HEAT-21", StringComparison.Ordinal));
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
