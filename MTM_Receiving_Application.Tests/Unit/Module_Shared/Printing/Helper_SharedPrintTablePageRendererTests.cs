using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// The page renderer fits a s_portrait page with the corrections column without clipping, splits a table
/// between rows with a repeating header, starts a new page where a block asks for one, and still
/// paginates a body of lines and an image that holds no table at all (FR-019, FR-078).
/// </summary>
public sealed class Helper_SharedPrintTablePageRendererTests
{
    private static readonly RectangleF s_portrait = new(0f, 0f, 190f, 260f);

    [Fact]
    public void BuildPlan_ShouldFitEveryColumnInsideThePage_WhenTheCorrectionsColumnIsAdded()
    {
        var block = Table(columns: 6, rows: 30);

        var columns = Helper_SharedPrintTablePageRenderer.ResolveColumns(
            block,
            new Model_PrintOptions { IncludeCorrectionsColumn = true }
        );

        var widths = Helper_SharedPrintTablePageRenderer.ResolveWidths(columns, s_portrait.Width);

        widths.Sum().Should().BeLessThanOrEqualTo(s_portrait.Width + 0.01f);
        columns.Last().Header.Should().Be(Helper_SharedPrintTablePageRenderer.CorrectionsHeader);
    }

    [Fact]
    public void BuildPlan_ShouldFitEveryItemInsideThePage_WhenTheTableOverflowsIt()
    {
        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            Document(Table(columns: 8, rows: 60)),
            new Model_PrintOptions { IncludeCorrectionsColumn = true },
            s_portrait
        );

        plan.Count.Should().BeGreaterThan(1, "the table is longer than one page");

        foreach (var page in plan.Pages)
        {
            foreach (var item in page.Items)
            {
                item.Bounds.Left.Should().BeGreaterThanOrEqualTo(s_portrait.Left - 0.01f);
                item.Bounds.Right.Should().BeLessThanOrEqualTo(s_portrait.Right + 0.01f);
                item.Bounds.Bottom.Should().BeLessThanOrEqualTo(s_portrait.Bottom + 0.01f);
            }
        }
    }

    [Fact]
    public void BuildPlan_ShouldRepeatTheHeaderOnEveryPage_WhenTheTableIsSplit()
    {
        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            Document(Table(columns: 3, rows: 80)),
            new Model_PrintOptions(),
            s_portrait
        );

        plan.Count.Should().BeGreaterThan(1);

        plan.Pages.Should()
            .OnlyContain(page =>
                page.Items.Count > 0
                && page.Items[0].Kind == Enum_PrintTableItemKind.TableHeader
            );
    }

    [Fact]
    public void BuildPlan_ShouldStartANewPage_WhenABlockAsksForOne()
    {
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Dunnage book",
            "normal-print-paper",
            Blocks:
            (Model_PrintBlock[])[
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "Cover"),
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    StartsNewPage: true,
                    Text: "Contents"
                ),
            ]
        );

        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            new Model_PrintOptions(),
            s_portrait
        );

        plan.Count.Should().Be(2);
        plan.Pages[1].Items.Single().Text.Should().Be("Contents");
    }

    [Fact]
    public void BuildPlan_ShouldPaginateABodyWithNoTable_WhenTheReportIsAChartAndLines()
    {
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Receiving analytics",
            "normal-print-paper",
            Blocks:
            (Model_PrintBlock[])[
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "Receiving analytics"),
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Image,
                    Image: Png(),
                    WidthMm: 170f,
                    Caption: "Loads by hour"
                ),
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "12 loads today"),
                new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "98% on time"),
            ]
        );

        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            new Model_PrintOptions(),
            s_portrait
        );

        plan.Count.Should().Be(1);
        plan.Pages[0]
            .Items.Select(item => item.Kind)
            .Should()
            .Contain(Enum_PrintTableItemKind.Image)
            .And.Contain(Enum_PrintTableItemKind.Text);
    }

    [Fact]
    public void BuildPlan_ShouldDrawAnImageAtItsOwnWidth_WhenOneIsAskedFor()
    {
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Report",
            "normal-print-paper",
            Blocks:
            (Model_PrintBlock[])[
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Image,
                    Image: Png(),
                    WidthMm: 45f,
                    Caption: "Photo"
                ),
            ]
        );

        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            new Model_PrintOptions(),
            s_portrait
        );

        var image = plan.Pages[0].Items.Single();

        image.Bounds.Width.Should().BeApproximately(45f, 0.01f, "the width asked for is the width drawn");
        image.Bounds.Right.Should().BeLessThanOrEqualTo(s_portrait.Right);
    }

    [Fact]
    public void BuildPlan_ShouldProduceNoPages_WhenThereIsNothingToPrint()
    {
        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            new Model_PrintDocument(Enum_PrintDocumentKind.Table, "Empty", "normal-print-paper"),
            new Model_PrintOptions(),
            s_portrait
        );

        plan.Count.Should().Be(0);
    }

    [Fact]
    public void Draw_ShouldDrawWithoutThrowing_WhenThePageIsRenderedToABitmap()
    {
        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            Document(Table(columns: 3, rows: 5)),
            new Model_PrintOptions(),
            s_portrait
        );

        using var bitmap = new Bitmap(200, 280);
        using var graphics = Graphics.FromImage(bitmap);

        var draw = () => Helper_SharedPrintTablePageRenderer.Draw(graphics, plan, 0);

        draw.Should().NotThrow();
    }

    private static Model_PrintBlock Table(int columns, int rows)
    {
        var definitions = Enumerable
            .Range(1, columns)
            .Select(index => new Model_PrintColumn($"c{index}", $"Column {index}", 0f, index > 1))
            .ToList();

        var body = Enumerable
            .Range(1, rows)
            .Select(row => (IReadOnlyList<string>)
                Enumerable.Range(1, columns).Select(column => $"r{row}c{column}").ToList())
            .ToList();

        return new Model_PrintBlock(
            Enum_PrintBlockKind.Table,
            Columns: definitions,
            Rows: body,
            Footer: "Page footer"
        );
    }

    private static Model_PrintDocument Document(Model_PrintBlock block) =>
        new(
            Enum_PrintDocumentKind.Table,
            "Shipments",
            "normal-print-paper",
            Blocks: (Model_PrintBlock[])[block]
        );

    private static byte[] Png()
    {
        using var bitmap = new Bitmap(40, 20);

        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.SteelBlue);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);

        return stream.ToArray();
    }
}
