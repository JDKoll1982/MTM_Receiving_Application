using System.Collections.Generic;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Module_Shared.ViewModels.Tests;

/// <summary>
/// The three cases of SC-004: a table-shaped type with a table block shows the column list, the sort, the
/// corrections column and the export; a label type shows none; and a table-shaped type whose document
/// holds no table block, such as a report of a chart and summary lines, also shows none (FR-022, FR-030,
/// SC-004).
/// </summary>
public sealed class ViewModel_Shared_PrintPreviewLabelTests
{
    [Fact]
    public void ShowsTableControls_ShouldBeFalse_WhenTheJobIsALabel()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview();

        preview.PrintType.Shape.Should().Be(Enum_PrintTypeShape.Label);
        preview.OffersTableShaping.Should().BeFalse();
        preview.ShowsTableControls.Should().BeFalse();
        preview.Table.Should().BeNull("a label has no columns to shape");
    }

    [Fact]
    public void ShowsTableControls_ShouldBeTrue_WhenATableShapedJobHoldsATableBlock()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(
            printTypeKey: PrintTypeCatalog.NormalPrintPaperKey,
            blocks: TableBlocks()
        );

        preview.PrintType.Shape.Should().Be(Enum_PrintTypeShape.Table);
        preview.OffersTableShaping.Should().BeTrue();
        preview.ShowsTableControls.Should().BeTrue();
        preview.Table.Should().NotBeNull();
        preview.Table!.Columns.Should().HaveCount(3);
        preview.Table.PageCount.Should().BeGreaterThan(0);
    }

    [Fact]
    public void ShowsTableControls_ShouldBeFalse_WhenATableShapedJobHoldsNoTableBlock()
    {
        // The receiving analytics report: a chart and summary lines on normal print paper.
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(
            printTypeKey: PrintTypeCatalog.NormalPrintPaperKey,
            blocks:
            (Model_PrintBlock[])[
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: "Receiving analytics",
                    Style: Enum_PrintTextStyle.Title
                ),
                new Model_PrintBlock(Enum_PrintBlockKind.Image, Caption: "Loads by hour"),
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "12 loads today"),
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "98% on time"),
            ]
        );

        preview.PrintType.Shape.Should().Be(Enum_PrintTypeShape.Table);
        preview
            .ShowsTableControls.Should()
            .BeFalse("there is no table, so there is nothing to shape");
        preview.Table.Should().BeNull();
    }

    private static IReadOnlyList<Model_PrintBlock> TableBlocks() =>
        (Model_PrintBlock[])[
            new Model_PrintBlock(
                Enum_PrintBlockKind.Table,
                Columns:
                (Model_PrintColumn[])[
                    new Model_PrintColumn("part", "Part", 40f, false),
                    new Model_PrintColumn("qty", "Qty", 20f, true),
                    new Model_PrintColumn("date", "Date", 30f, false),
                ],
                Rows: (IReadOnlyList<string>[])[(string[])["A-100", "30", "2026-12-02"]]
            ),
        ];
}
