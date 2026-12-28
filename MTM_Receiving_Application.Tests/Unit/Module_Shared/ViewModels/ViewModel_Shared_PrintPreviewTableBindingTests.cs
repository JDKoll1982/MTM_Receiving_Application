using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The window's table controls reach the job: the columns, their order, the sort and the corrections
/// column are the ones the pages are drawn from, `Export to Excel` writes the same choices, and a job
/// with no table shows none of it (FR-026 … FR-031, SC-004).
/// </summary>
public sealed class ViewModel_Shared_PrintPreviewTableBindingTests
{
    [Fact]
    public void TableControls_ShouldBeOnShow_WhenTheDocumentCarriesATable()
    {
        var preview = CreateTablePreview();

        preview.OffersTableShaping.Should().BeTrue();
        preview.ShowsTableControls.Should().BeTrue();
        preview
            .TableControlsVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Visible);
        preview.TableColumns.Select(column => column.Key).Should().Equal("part", "qty", "date");
        preview.TablePageCountText.Should().Contain("pages");
        preview.CanExportTable.Should().BeTrue();
    }

    [Fact]
    public void TableControls_ShouldStayAway_WhenTheJobIsALabel()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview();

        preview.Table.Should().BeNull();
        preview.ShowsTableControls.Should().BeFalse();
        preview
            .TableControlsVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Collapsed);
        preview.TableColumns.Should().BeEmpty("the list binds to one thing and never to a missing parent");
        preview.TableSortOptions.Should().BeEmpty();
        preview.CanExportTable.Should().BeFalse();
        preview.TablePageCountText.Should().BeEmpty();
    }

    [Fact]
    public void TableControls_ShouldStayAway_WhenATableShapedReportCarriesNoTable()
    {
        var preview = CreatePreview(ReportWithoutTable());

        preview.OffersTableShaping.Should().BeTrue("the print type is table-shaped");
        preview
            .ShowsTableControls.Should()
            .BeFalse("a report of summary lines has no columns to shape");
        preview.Table.Should().BeNull();
    }

    [Fact]
    public void TableColumns_ShouldReachTheJob_WhenAColumnIsUnticked()
    {
        var preview = CreateTablePreview();

        preview.TableColumns.Single(column => column.Key == "qty").IsVisible = false;

        preview.PrintOptions.VisibleColumns.Should().Equal("part", "date");
        preview.TableSortOptions.Select(column => column.Key).Should().Equal("part", "date");
    }

    [Fact]
    public void TableColumns_ShouldReachTheJob_WhenAColumnIsMoved()
    {
        var preview = CreateTablePreview();

        preview.TableColumns.Single(column => column.Key == "date").MoveUpCommand.Execute(null);

        preview.PrintOptions.VisibleColumns.Should().Equal("part", "date", "qty");
    }

    [Fact]
    public void TableShaping_ShouldReachTheJob_WhenTheSortAndCorrectionsChange()
    {
        var preview = CreateTablePreview();

        preview.TableSortColumnKey = "qty";
        preview.TableSortDescending = true;
        preview.TableIncludeCorrections = true;

        preview.PrintOptions.SortColumnKey.Should().Be("qty");
        preview.PrintOptions.SortDescending.Should().BeTrue();
        preview.PrintOptions.IncludeCorrectionsColumn.Should().BeTrue();
    }

    [Fact]
    public void TableShaping_ShouldFollowTheControls_WhenTheSortColumnFallsBack()
    {
        var preview = CreateTablePreview();

        preview.TableSortColumnKey = "qty";
        preview.TableColumns.Single(column => column.Key == "qty").IsVisible = false;

        preview
            .TableSortColumnKey.Should()
            .Be("part", "a hidden sort column falls back, and the window has to be told");
    }

    [Fact]
    public async Task ExportTableAsync_ShouldWriteTheShapedTable_WhenTheOperatorExports()
    {
        var exporter = new RecordingExporter();
        var preview = CreateTablePreview(exporter);

        preview.TableColumns.Single(column => column.Key == "date").MoveUpCommand.Execute(null);

        await preview.ExportTableAsync(@"C:\temp\shipments.xlsx");

        exporter.Path.Should().Be(@"C:\temp\shipments.xlsx");
        exporter.Options!.VisibleColumns.Should().Equal("part", "date", "qty");
        preview.TableResultText.Should().Contain("Exported");
    }

    [Fact]
    public async Task ExportTableAsync_ShouldSaySo_WhenThereIsNothingToExport()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview();
        var exporter = new RecordingExporter();

        await preview.ExportTableAsync(@"C:\temp\nothing.xlsx");

        exporter.Path.Should().BeNull();
        preview.TableResultText.Should().BeEmpty();
    }

    private static ViewModel_Shared_PrintPreview CreateTablePreview(
        IService_SharedPrintExcelExporter? exporter = null
    ) => CreatePreview(TableDocument(), exporter);

    private static ViewModel_Shared_PrintPreview CreatePreview(
        Model_PrintDocument document,
        IService_SharedPrintExcelExporter? exporter = null
    )
    {
        var bitmap = new Bitmap(110, 85);

        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.White);
        }

        return new ViewModel_Shared_PrintPreview(
            (Image[])[bitmap],
            document,
            new Model_PrintSetup { PrinterName = "Receiving Printer", FavoriteSettingName = "Label Paper" },
            settings: null,
            printers: null,
            exporter
        );
    }

    private static Model_PrintDocument TableDocument() =>
        new(
            Enum_PrintDocumentKind.Table,
            "Shipments",
            PrintTypeCatalog.NormalPrintPaperKey,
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
                    Rows:
                    (IReadOnlyList<string>[])[
                        (string[])["B-200", "10", "2026-12-01"],
                        (string[])["A-100", "30", "2026-12-02"],
                        (string[])["C-300", "20", "2026-12-03"],
                    ]
                ),
            ]
        );

    private static Model_PrintDocument ReportWithoutTable() =>
        new(
            Enum_PrintDocumentKind.Table,
            "Receiving analytics",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks:
            (Model_PrintBlock[])[
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "Receiving analytics"),
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "12 loads today"),
            ]
        );

    private sealed class RecordingExporter : IService_SharedPrintExcelExporter
    {
        public string? Path { get; private set; }

        public Model_PrintOptions? Options { get; private set; }

        public Task<Model_Dao_Result> ExportAsync(
            string path,
            Model_PrintDocument document,
            Model_PrintOptions options
        )
        {
            Path = path;
            Options = options;

            return Task.FromResult(Model_Dao_Result_Factory.Success());
        }
    }
}
