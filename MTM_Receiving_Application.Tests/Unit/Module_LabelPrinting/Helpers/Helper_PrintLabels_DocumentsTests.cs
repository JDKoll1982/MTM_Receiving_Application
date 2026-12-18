using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Reporting.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Helpers;

public sealed class Helper_PrintLabels_DocumentsTests
{
    private static Model_ReportRow CreateRow(
        string part,
        decimal quantity,
        string lot,
        DateTime date
    ) => new()
    {
        PartNumber = part,
        PartDescription = $"TEST-{part}",
        Quantity = quantity,
        WeightLbs = quantity,
        HeatLotNumber = lot,
        CreatedDate = date,
        TransactionDate = date,
        EmployeeNumber = "42",
    };

    [Fact]
    public void ApplyRowDisplayMode_ShouldReturnAllRows_WhenRawRowsSelected()
    {
        var rows = new List<Model_ReportRow>
        {
            CreateRow("TEST-A", 1m, "TEST-L1", new DateTime(2026, 1, 1)),
            CreateRow("TEST-A", 2m, "TEST-L1", new DateTime(2026, 1, 1)),
        };

        var result = Helper_PrintLabels_Documents.ApplyRowDisplayMode(
            rows,
            Enum_ReportingPreviewRowDisplayMode.RawRows
        );

        result.Should().HaveCount(2);
    }

    [Fact]
    public void ApplyRowDisplayMode_ShouldCollapseAndSum_WhenUniquePartNumbersEntireDateRange()
    {
        var rows = new List<Model_ReportRow>
        {
            CreateRow("TEST-A", 2m, "TEST-L1", new DateTime(2026, 1, 1)),
            CreateRow("TEST-A", 3m, "TEST-L2", new DateTime(2026, 1, 2)),
            CreateRow("TEST-B", 1m, "TEST-L3", new DateTime(2026, 1, 2)),
        };

        var result = Helper_PrintLabels_Documents.ApplyRowDisplayMode(
            rows,
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersEntireDateRange
        );

        result.Should().HaveCount(2);
        result.Single(row => row.PartNumber == "TEST-A").Quantity.Should().Be(5m);
        result.Single(row => row.PartNumber == "TEST-A").WeightLbs.Should().Be(5m);
    }

    [Fact]
    public void ApplyRowDisplayMode_ShouldGroupByDayAndPart_WhenPerDayMode()
    {
        var rows = new List<Model_ReportRow>
        {
            CreateRow("TEST-A", 2m, "TEST-L1", new DateTime(2026, 1, 1)),
            CreateRow("TEST-A", 3m, "TEST-L1", new DateTime(2026, 1, 1)),
            CreateRow("TEST-A", 4m, "TEST-L1", new DateTime(2026, 1, 2)),
        };

        var result = Helper_PrintLabels_Documents.ApplyRowDisplayMode(
            rows,
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay
        );

        result.Should().HaveCount(2);
        result[0].Quantity.Should().Be(5m);
        result[1].Quantity.Should().Be(4m);
    }

    [Fact]
    public void SortRows_ShouldOrderBySavedColumn_WhenSortKeyIsProvided()
    {
        var rows = new List<Model_ReportRow>
        {
            CreateRow("TEST-B", 1m, "TEST-L1", new DateTime(2026, 1, 1)),
            CreateRow("TEST-A", 2m, "TEST-L2", new DateTime(2026, 1, 1)),
        };

        var result = Helper_PrintLabels_Documents.SortRows(
            rows,
            nameof(Model_ReportRow.PartNumber),
            Enum_ReportingPreviewSortDirection.Ascending
        );

        result.Select(row => row.PartNumber).Should().Equal("TEST-A", "TEST-B");
    }

    [Fact]
    public void SortRows_ShouldSortNumerically_WhenQuantityColumnIsSaved()
    {
        var rows = new List<Model_ReportRow>
        {
            CreateRow("TEST-A", 9m, "TEST-L1", new DateTime(2026, 1, 1)),
            CreateRow("TEST-B", 10m, "TEST-L2", new DateTime(2026, 1, 1)),
        };

        var result = Helper_PrintLabels_Documents.SortRows(
            rows,
            nameof(Model_ReportRow.DisplayQuantity),
            Enum_ReportingPreviewSortDirection.Descending
        );

        result[0].PartNumber.Should().Be("TEST-B");
    }

    [Fact]
    public void CreateEndOfDayReportDocument_ShouldUseSavedColumnsAndSort_WhenSettingsPresent()
    {
        var sections = new List<Model_ReportSection>
        {
            new()
            {
                ModuleName = "Receiving",
                Title = "Receiving Activity",
                Rows = new System.Collections.ObjectModel.ObservableCollection<Model_ReportRow>(
                    (Model_ReportRow[])[
                        CreateRow("TEST-B", 1m, "TEST-L1", new DateTime(2026, 1, 1)),
                        CreateRow("TEST-A", 2m, "TEST-L2", new DateTime(2026, 1, 1)),
                    ]
                ),
            },
        };
        var settings = new Model_ReportingPreviewSettings
        {
            RowDisplayMode = Enum_ReportingPreviewRowDisplayMode.RawRows,
            ModuleSettings = new Dictionary<string, Model_ReportingPreviewModuleSettings>(
                StringComparer.OrdinalIgnoreCase
            )
            {
                ["Receiving"] = new()
                {
                    IncludedColumnKeys = new List<string>
                    {
                        nameof(Model_ReportRow.HeatLotNumber),
                        nameof(Model_ReportRow.PartNumber),
                    },
                    SelectedSortOptionKey = nameof(Model_ReportRow.PartNumber),
                    SelectedSortDirection = Enum_ReportingPreviewSortDirection.Ascending,
                },
            },
        };

        var document = Helper_PrintLabels_Documents.CreateEndOfDayReportDocument(
            "End of Day Report",
            sections,
            settings
        );

        var table = document.Blocks!.Single(block => block.Kind == Enum_PrintBlockKind.Table);
        table.Columns!.Select(column => column.Key)
            .Should()
            .Equal(nameof(Model_ReportRow.HeatLotNumber), nameof(Model_ReportRow.PartNumber));
        table.Rows![0][1].Should().Be("TEST-A");
    }

    [Fact]
    public void CreateEndOfDayReportDocument_ShouldUseDefaultColumns_WhenNoSavedSettings()
    {
        var sections = new List<Model_ReportSection>
        {
            new()
            {
                ModuleName = "Receiving",
                Title = "Receiving Activity",
                Rows = new System.Collections.ObjectModel.ObservableCollection<Model_ReportRow>(
                    (Model_ReportRow[])[CreateRow("TEST-A", 2m, "TEST-L1", new DateTime(2026, 1, 1))]
                ),
            },
        };

        var document = Helper_PrintLabels_Documents.CreateEndOfDayReportDocument(
            "End of Day Report",
            sections,
            null
        );

        var table = document.Blocks!.Single(block => block.Kind == Enum_PrintBlockKind.Table);
        table.Columns!.Should().Contain(column => column.Key == nameof(Model_ReportRow.PartNumber));
    }

    [Fact]
    public void CreateDeliveryScheduleDocument_ShouldIncludeThirteenColumns_WhenRowsProvided()
    {
        var rows = new List<Model_Tool_DeliveryScheduleLine>
        {
            new()
            {
                PoNumber = "TEST-PO",
                VendorName = "TEST-VENDOR",
                PartNumber = "TEST-PART",
            },
        };

        var document = Helper_PrintLabels_Documents.CreateDeliveryScheduleDocument(null, null, rows);

        var table = document.Blocks!.Single(block => block.Kind == Enum_PrintBlockKind.Table);
        table.Columns!.Should().HaveCount(13);
        table.Rows!.Should().HaveCount(1);
    }

    [Fact]
    public void CreatePartDossierDocument_ShouldIncludeTitleAndPartSection_WhenCardsProvided()
    {
        var cards = new List<Model_Tool_MaterialAvailabilityCard>
        {
            new()
            {
                PartId = "TEST-PART",
                PartDescription = "Test part",
                TotalPositiveQuantity = 12m,
            },
        };

        var document = Helper_PrintLabels_Documents.CreatePartDossierDocument(
            cards,
            "Part Number",
            "TEST-PART",
            "002",
            "30"
        );

        document.Title.Should().Be("Stock & Supply Report");
        document
            .Blocks!.Should()
            .Contain(block => block.Text == "TEST-PART — Description: Test part");
    }

    [Fact]
    public void CreateTransactionSheetDocument_ShouldIncludeWriteInTable_WhenCardsProvided()
    {
        var cards = new List<Model_Tool_MaterialAvailabilityCard>
        {
            new() { PartId = "TEST-PART", PartDescription = "Test part" },
        };

        var document = Helper_PrintLabels_Documents.CreateTransactionSheetDocument(
            cards,
            "TEST-START to TEST-STOP",
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 2)
        );

        var table = document.Blocks!.Single(block => block.Kind == Enum_PrintBlockKind.Table);
        table.Rows!.Should().HaveCount(6);
    }

    [Fact]
    public void CreateTransactionSheetDocument_ShouldPrintQuantityAndSkidCount_WhenCountsProvided()
    {
        var cards = new List<Model_Tool_MaterialAvailabilityCard>
        {
            new()
            {
                PartId = "TEST-PART",
                PartDescription = "Test part",
                TotalPositiveQuantity = 12m,
            },
        };

        var document = Helper_PrintLabels_Documents.CreateTransactionSheetDocument(
            cards,
            "TEST-START to TEST-STOP",
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 2),
            new Dictionary<string, int> { ["TEST-PART"] = 4 }
        );

        document.Blocks!.Should().Contain(block => block.Text == "Quantity: 12 · Skids / Pkgs: 4");
    }

    [Fact]
    public void CreateReceivingAnalyticsDocument_ShouldIncludeSummaryLines_WhenPointsProvided()
    {
        var input = new Model_PrintLabels_ReceivingAnalyticsInput(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 7, 0, 0, 0, TimeSpan.Zero),
            false,
            "Day",
            true,
            true,
            true,
            true,
            true
        );
        var points = new List<Model_Tool_ReceivingAnalyticsPoint>
        {
            new()
            {
                Date = new DateTime(2026, 1, 2),
                Category = "Parts",
                LineCount = 3,
            },
        };
        var stats = new Model_Tool_ReceivingAnalyticsStats
        {
            TotalLines = 3,
            AvgPerDay = 0.4,
            PeakDay = 3,
        };

        var document = Helper_PrintLabels_Documents.CreateReceivingAnalyticsDocument(
            input,
            points,
            stats
        );

        document.Title.Should().Be("Receiving Analytics");
        document.Blocks!.Should().Contain(block => block.Text == "Total Lines: 3");
    }
}
