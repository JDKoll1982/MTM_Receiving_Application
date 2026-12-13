using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Services;

/// <summary>
/// The workbook holds the visible columns in on-screen order and the rows as shown, and an export with
/// nothing to write is refused rather than written empty (FR-029, FR-032, SC-007).
/// </summary>
public sealed class Service_SharedPrintExcelExporterTests
{
    [Fact]
    public async Task ExportAsync_ShouldWriteTheVisibleColumnsInOrder_WhenSomeAreHiddenAndMoved()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mtm-export-{Guid.NewGuid():N}.xlsx");

        try
        {
            var result = await new Service_SharedPrintExcelExporter().ExportAsync(
                path,
                Document(),
                new Model_PrintOptions
                {
                    VisibleColumns = (string[])["date", "part"],
                    SortColumnKey = "date",
                }
            );

            result.Success.Should().BeTrue(result.ErrorMessage);

            using var workbook = new XLWorkbook(path);
            var sheet = workbook.Worksheet(1);

            sheet.Cell(1, 1).GetString().Should().Be("Date");
            sheet.Cell(1, 2).GetString().Should().Be("Part");
            sheet.Cell(1, 3).GetString().Should().BeEmpty("only two columns were visible");

            sheet.Cell(2, 1).GetString().Should().Be("2026-12-01");
            sheet.Cell(2, 2).GetString().Should().Be("B-200");
            sheet.Cell(3, 1).GetString().Should().Be("2026-12-02");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ExportAsync_ShouldRefuse_WhenThereAreNoRowsToWrite()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mtm-export-{Guid.NewGuid():N}.xlsx");

        var result = await new Service_SharedPrintExcelExporter().ExportAsync(
            path,
            Document(rows: (IReadOnlyList<string>[])[]),
            new Model_PrintOptions()
        );

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("no rows");
        File.Exists(path).Should().BeFalse("nothing was written");
    }

    [Fact]
    public async Task ExportAsync_ShouldRefuse_WhenTheDocumentHasNoTable()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mtm-export-{Guid.NewGuid():N}.xlsx");

        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Receiving analytics",
            "normal-print-paper",
            Blocks: (Model_PrintBlock[])[new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "12 loads today")]
        );

        var result = await new Service_SharedPrintExcelExporter().ExportAsync(
            path,
            document,
            new Model_PrintOptions()
        );

        result.Success.Should().BeFalse();
        File.Exists(path).Should().BeFalse();
    }

    private static Model_PrintDocument Document(
        IReadOnlyList<IReadOnlyList<string>>? rows = null
    ) =>
        new(
            Enum_PrintDocumentKind.Table,
            "Shipments",
            "normal-print-paper",
            Blocks:
            (Model_PrintBlock[])[
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Table,
                    Columns:
                    (Model_PrintColumn[])[
                        new Model_PrintColumn("part", "Part", 40f, false),
                        new Model_PrintColumn("qty", "Qty", 20f, true),
                        new Model_PrintColumn("date", "Date", 30f, false),
                    ],
                    Rows: rows
                        ?? (IReadOnlyList<string>[])[
                            (string[])["B-200", "10", "2026-12-01"],
                            (string[])["A-100", "30", "2026-12-02"],
                        ]
                ),
            ]
        );
}
