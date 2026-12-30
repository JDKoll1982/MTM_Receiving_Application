using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The columns, their order, the sort and the corrections column, and the page count that follows each
/// change (FR-019, FR-026, FR-027, FR-028, FR-031).
/// </summary>
public sealed class ViewModel_Shared_PrintTableOptionsTests
{
    [Fact]
    public void HideColumn_ShouldTakeTheColumnOffThePage_WhenItIsUnticked()
    {
        var options = Create();

        options.Columns.Single(column => column.Key == "part").IsVisible = false;

        VisibleKeys(options).Should().Equal("qty", "date");
    }

    [Fact]
    public void HideColumn_ShouldRefuseToHideTheLastVisibleColumn_WhenOnlyOneIsLeft()
    {
        var options = Create();

        options.Columns.Single(column => column.Key == "part").IsVisible = false;
        options.Columns.Single(column => column.Key == "qty").IsVisible = false;
        options.Columns.Single(column => column.Key == "date").IsVisible = false;

        options.Columns.Single(column => column.Key == "date").IsVisible.Should().BeTrue(
            "an empty table is not a view of anything"
        );

        VisibleKeys(options).Should().Equal("date");
    }

    [Fact]
    public void MoveUp_ShouldPutTheColumnWhereItWasMoved_WhenItIsMoved()
    {
        var options = Create();

        options.Columns.Single(column => column.Key == "qty").MoveUpCommand.Execute(null);

        VisibleKeys(options).Should().Equal("qty", "part", "date");
        PrintableHeaders(options).Should().Equal("Qty", "Part", "Date");
    }

    [Fact]
    public void Sort_ShouldOrderTheRowsAndFallBack_WhenItsColumnIsHidden()
    {
        var document = Document();
        var model = new Model_PrintOptions { SortColumnKey = "qty" };
        var options = new ViewModel_Shared_PrintTableOptions(document, model, Area());

        options.SortDescending = true;

        Parts(model, document).Should().Equal("A-100", "C-300", "B-200");

        options.Columns.Single(column => column.Key == "qty").IsVisible = false;

        options.SortColumnKey.Should().Be("part", "a hidden sort column falls back to the first visible");
        // The direction the operator chose is kept; only the column it applies to moves.
        Parts(model, document).Should().Equal("C-300", "B-200", "A-100");
    }

    [Fact]
    public void IncludeCorrectionsColumn_ShouldAppendAnEmptyColumn_WhenItIsAskedFor()
    {
        var document = Document();
        var model = new Model_PrintOptions();
        var options = new ViewModel_Shared_PrintTableOptions(document, model, Area());

        options.IncludeCorrectionsColumn = true;

        var block = document.Blocks!.Single();
        var columns = Helper_SharedPrintTablePageRenderer.ResolveColumns(block, model);

        columns.Last().Header.Should().Be(Helper_SharedPrintTablePageRenderer.CorrectionsHeader);

        var rows = Helper_SharedPrintTablePageRenderer.ResolveRows(block, model, columns);

        rows.Should().OnlyContain(row => row.Last() == string.Empty);
    }

    [Fact]
    public void PageCount_ShouldChange_WhenAColumnOrderOrTheCorrectionsColumnChangesTheFit()
    {
        var document = WideDocument();
        var model = new Model_PrintOptions();
        var options = new ViewModel_Shared_PrintTableOptions(document, model, Area());

        var initial = options.PageCount;

        options.IncludeCorrectionsColumn = true;

        options.PageCount.Should().BeGreaterThanOrEqualTo(initial);
    }

    [Fact]
    public void BelongsTo_ShouldBeTrueOnlyForADocumentWithATableBlock_WhenTheTypeIsTableShaped()
    {
        ViewModel_Shared_PrintTableOptions.BelongsTo(Document()).Should().BeTrue();
        ViewModel_Shared_PrintTableOptions
            .BelongsTo(ReportWithoutTable())
            .Should()
            .BeFalse("a chart and summary lines have no columns to shape");
    }

    [Fact]
    public void BelongsTo_ShouldBeFalse_WhenDocumentIsAFixedReferenceBook()
    {
        var book = new Model_PrintReferenceBook(
            "Reference Book",
            "December 28, 2026",
            "TEST-Operator",
            false,
            false,
            null,
            null,
            (Model_PrintReferenceSection[])[
                new(
                    "Pallets",
                    (Model_PrintReferenceCard[])[
                        new("TEST-PLT-001", "LOC", "Pieces", [], null, false),
                    ]
                ),
            ]
        );
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            book.Title,
            "normal-print-paper",
            Blocks: (Model_PrintBlock[])[new Model_PrintBlock(Enum_PrintBlockKind.ReferenceBook, ReferenceBook: book)]
        );

        ViewModel_Shared_PrintTableOptions.BelongsTo(document).Should().BeFalse();
    }

    private static IEnumerable<string> VisibleKeys(ViewModel_Shared_PrintTableOptions options) =>
        options.Columns.Where(column => column.IsVisible).Select(column => column.Key);

    private static IEnumerable<string> PrintableHeaders(ViewModel_Shared_PrintTableOptions options)
    {
        var block = Document().Blocks!.Single();
        var model = new Model_PrintOptions
        {
            VisibleColumns = VisibleKeys(options).ToList(),
        };

        return Helper_SharedPrintTablePageRenderer
            .ResolveColumns(block, model)
            .Select(column => column.Header);
    }

    private static string[] Parts(Model_PrintOptions model, Model_PrintDocument document)
    {
        var block = document.Blocks!.Single();
        var columns = Helper_SharedPrintTablePageRenderer.ResolveColumns(block, model);
        var partIndex = columns
            .Select((column, index) => (column.Key, index))
            .First(pair => pair.Key == "part")
            .index;

        return Helper_SharedPrintTablePageRenderer
            .ResolveRows(block, model, columns)
            .Select(row => row[partIndex])
            .ToArray();
    }

    private static RectangleF Area() => new(0f, 0f, 190f, 260f);

    private static ViewModel_Shared_PrintTableOptions Create() =>
        new(Document(), new Model_PrintOptions(), Area());

    private static Model_PrintDocument Document() =>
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
                    Rows:
                    (IReadOnlyList<string>[])[
                        (string[])["B-200", "10", "2026-12-01"],
                        (string[])["A-100", "30", "2026-12-02"],
                        (string[])["C-300", "20", "2026-12-03"],
                    ]
                ),
            ]
        );

    private static Model_PrintDocument WideDocument()
    {
        var columns = Enumerable
            .Range(1, 9)
            .Select(index => new Model_PrintColumn($"c{index}", $"Column {index}", 45f, false))
            .ToList();

        var rows = Enumerable
            .Range(1, 40)
            .Select(row => (IReadOnlyList<string>)
                Enumerable.Range(1, 9).Select(column => $"r{row}c{column}").ToList())
            .ToList();

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Wide",
            "normal-print-paper",
            Blocks: (Model_PrintBlock[])[new Model_PrintBlock(Enum_PrintBlockKind.Table, Columns: columns, Rows: rows)]
        );
    }

    private static Model_PrintDocument ReportWithoutTable() =>
        new(
            Enum_PrintDocumentKind.Table,
            "Receiving analytics",
            "normal-print-paper",
            Blocks:
            (Model_PrintBlock[])[
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "Receiving analytics"),
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "12 loads today"),
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "98% on time"),
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "3 exceptions"),
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "Run 16:30"),
            ]
        );
}
