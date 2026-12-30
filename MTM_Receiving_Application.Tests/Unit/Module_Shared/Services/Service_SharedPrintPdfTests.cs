using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Services;

/// <summary>
/// The saved PDF comes from the same plan the page renderer draws, so its pages break where the paper's
/// do (FR-032, FR-051).
/// </summary>
public sealed class Service_SharedPrintPdfTests
{
    private const float PageWidthMm = 215.9f;
    private const float PageHeightMm = 279.4f;

    [Fact]
    public async Task WriteAsync_ShouldWriteAPdf_WhenTheDocumentHasPages()
    {
        var path = TempPath();

        try
        {
            var result = await new Service_SharedPrintPdf().WriteAsync(
                path,
                Document(),
                new Model_PrintOptions(),
                PageWidthMm,
                PageHeightMm
            );

            result.IsSuccess.Should().BeTrue(result.ErrorMessage);
            File.Exists(path).Should().BeTrue();
            new FileInfo(path).Length.Should().BeGreaterThan(0);

            var header = new byte[4];

            using (var stream = File.OpenRead(path))
            {
                stream.ReadExactly(header);
            }

            System.Text.Encoding.ASCII.GetString(header).Should().Be("%PDF");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task WriteAsync_ShouldWriteAsManyPagesAsThePlan_WhenTheTableOverflows()
    {
        var document = Document(rows: 90);

        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            new Model_PrintOptions(),
            new RectangleF(0f, 0f, PageWidthMm, PageHeightMm)
        );

        plan.Count.Should().BeGreaterThan(1, "the table is longer than one page");

        var path = TempPath();

        try
        {
            var result = await new Service_SharedPrintPdf().WriteAsync(
                path,
                document,
                new Model_PrintOptions(),
                PageWidthMm,
                PageHeightMm
            );

            result.IsSuccess.Should().BeTrue(result.ErrorMessage);
            result.Data.Should().Be(plan.Count, "the PDF is driven by the plan's pages");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task WriteAsync_ShouldRefuseAnEmptyDocument_WhenThereIsNothingToWrite()
    {
        var path = TempPath();

        var result = await new Service_SharedPrintPdf().WriteAsync(
            path,
            new Model_PrintDocument(Enum_PrintDocumentKind.Table, "Empty", "normal-print-paper"),
            new Model_PrintOptions(),
            PageWidthMm,
            PageHeightMm
        );

        result.IsSuccess.Should().BeFalse();
        File.Exists(path).Should().BeFalse("nothing was written");
    }

    [Fact]
    public async Task WriteAsync_ShouldRefuseAJobWithNoFile_WhenNoPathIsGiven()
    {
        var result = await new Service_SharedPrintPdf().WriteAsync(
            " ",
            Document(),
            new Model_PrintOptions(),
            PageWidthMm,
            PageHeightMm
        );

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task WriteAsync_ShouldDrawTextTableRowsAndAnImage_WhenTheDocumentHoldsAllThree()
    {
        var path = TempPath();

        try
        {
            var result = await new Service_SharedPrintPdf().WriteAsync(
                path,
                Document(rows: 6, withImage: true),
                new Model_PrintOptions { IncludeCorrectionsColumn = true },
                PageWidthMm,
                PageHeightMm
            );

            result.IsSuccess.Should().BeTrue(result.ErrorMessage);
            new FileInfo(path).Length.Should().BeGreaterThan(1000);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task WriteAsync_ShouldWriteReferencePages_WhenBookProfileIsUsed()
    {
        var book = new Model_PrintReferenceBook(
            "Reference Book",
            "December 28, 2026",
            "TEST-Operator",
            true,
            true,
            Logo: null,
            FallbackPhoto: null,
            (Model_PrintReferenceSection[])[
                new(
                    "Pallets",
                    (Model_PrintReferenceCard[])[
                        new(
                            "TEST-PLT-001",
                            "DOCK-B02",
                            "Pieces",
                            (Model_PrintReferenceField[])[new("Material", "Wood")],
                            Photo: null,
                            PhotoAttached: false
                        ),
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
        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            new Model_PrintOptions(),
            new RectangleF(0f, 0f, PageWidthMm, PageHeightMm),
            new SizeF(PageWidthMm, PageHeightMm)
        );
        var path = TempPath();

        try
        {
            var result = await new Service_SharedPrintPdf().WriteAsync(
                path,
                document,
                new Model_PrintOptions(),
                PageWidthMm,
                PageHeightMm
            );

            result.IsSuccess.Should().BeTrue(result.ErrorMessage);
            result.Data.Should().Be(plan.Count);
            new FileInfo(path).Length.Should().BeGreaterThan(1000);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string TempPath() =>
        Path.Combine(Path.GetTempPath(), $"mtm-pdf-{Guid.NewGuid():N}.pdf");

    private static Model_PrintDocument Document(int rows = 3, bool withImage = false)
    {
        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: "Shipments",
                Style: Enum_PrintTextStyle.Title
            ),
            new(Enum_PrintBlockKind.Text, Text: "Built for the end of the day"),
            new(
                Enum_PrintBlockKind.Table,
                Columns:
                (Model_PrintColumn[])[
                    new Model_PrintColumn("part", "Part", 40f, false),
                    new Model_PrintColumn("qty", "Qty", 20f, true),
                ],
                Rows: Enumerable
                    .Range(1, rows)
                    .Select(row => (IReadOnlyList<string>)new[] { $"TEST-{row:00}", row.ToString() })
                    .ToList()
            ),
        };

        if (withImage)
        {
            blocks.Add(new Model_PrintBlock(Enum_PrintBlockKind.Image, Image: Png(), WidthMm: 45f));
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Shipments",
            "normal-print-paper",
            Blocks: blocks
        );
    }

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
