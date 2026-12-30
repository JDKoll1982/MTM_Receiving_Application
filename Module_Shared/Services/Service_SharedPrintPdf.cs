using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Writes a table-shaped document to a PDF from the same plan the page renderer draws, so the saved copy
/// breaks its pages where the paper does (FR-032, FR-051).
/// </summary>
/// <remarks>
/// The plan decides the page breaks, the item frames and the type sizes; this writer only re-draws those
/// frames with QuestPDF. Nothing here re-flows the document, which is why a PDF cannot paginate differently
/// from the preview. Text is clamped to one line per item rather than wrapped, matching the renderer.
/// </remarks>
public sealed class Service_SharedPrintPdf : IService_SharedPrintPdf
{
    private const string FontFamily = "Segoe UI";

    static Service_SharedPrintPdf()
    {
        // QuestPDF requires an explicit license selection; MTM qualifies for the community license
        // (under $1M USD annual revenue).
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <inheritdoc />
    public Task<Model_Dao_Result<int>> WriteAsync(
        string path,
        Model_PrintDocument document,
        Model_PrintOptions options,
        float pageWidthMm,
        float pageHeightMm,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return Task.FromResult(Model_Dao_Result_Factory.Failure<int>("No file was named for the PDF."));
        }

        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(options);

        if (pageWidthMm <= 0f || pageHeightMm <= 0f)
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure<int>("The page size is not usable.")
            );
        }

        var area = new RectangleF(0f, 0f, pageWidthMm, pageHeightMm);
        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            options,
            area,
            new SizeF(pageWidthMm, pageHeightMm)
        );

        if (plan.Count == 0)
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure<int>("There is nothing to write to a PDF.")
            );
        }

        try
        {
            Document
                .Create(container =>
                {
                    foreach (var page in plan.Pages)
                    {
                        container.Page(pdfPage =>
                        {
                            pdfPage.Size(new PageSize(pageWidthMm, pageHeightMm, Unit.Millimetre));
                            pdfPage.Margin(0);
                            pdfPage.DefaultTextStyle(style => style.FontFamily(FontFamily));

                            if (page.Reference is not null)
                            {
                                var pagePng = Helper_ReferenceBookPageRenderer.RenderPageToPng(
                                    page.Reference,
                                    pageWidthMm,
                                    pageHeightMm
                                );

                                pdfPage.Content().Image(pagePng).FitArea();
                                return;
                            }

                            pdfPage.Content().Layers(layers =>
                            {
                                var isFirst = true;

                                foreach (var item in page.Items)
                                {
                                    // QuestPDF's layers need one primary layer, so the first item owns it.
                                    var layer = isFirst ? layers.PrimaryLayer() : layers.Layer();
                                    isFirst = false;

                                    layer
                                        .TranslateX(item.Bounds.Left, Unit.Millimetre)
                                        .TranslateY(item.Bounds.Top, Unit.Millimetre)
                                        .Width(item.Bounds.Width, Unit.Millimetre)
                                        .Height(item.Bounds.Height, Unit.Millimetre)
                                        .Element(element => DrawItem(element, item));
                                }
                            });
                        });
                    }
                })
                .GeneratePdf(path);

            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(Model_Dao_Result_Factory.Success<int>(plan.Count));
        }
        catch (Exception exception)
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure<int>(
                    $"The PDF could not be written: {exception.Message}",
                    exception
                )
            );
        }
    }

    /// <summary>Draws one planned item inside the frame the plan gave it.</summary>
    private static void DrawItem(IContainer container, Model_PrintTableItem item)
    {
        switch (item.Kind)
        {
            case Enum_PrintTableItemKind.Text:
            case Enum_PrintTableItemKind.Footer:
                DrawLine(container, item.Text ?? string.Empty, item.Style, false);
                break;

            case Enum_PrintTableItemKind.Image:
                if (item.Image is { Length: > 0 })
                {
                    container.Image(item.Image).FitWidth();
                }

                break;

            default:
                DrawCells(container, item.Cells ?? (Model_PrintTableCell[])[]);
                break;
        }
    }

    private static void DrawLine(
        IContainer container,
        string text,
        Enum_PrintTextStyle style,
        bool alignRight
    )
    {
        var target = alignRight ? container.AlignRight() : container.AlignLeft();

        target
            .AlignMiddle()
            .Text(text)
            .FontSize(Helper_SharedPrintTablePageRenderer.PointSizeFor(style))
            .ClampLines(1);
    }

    private static void DrawCells(IContainer container, IReadOnlyList<Model_PrintTableCell> cells)
    {
        if (cells.Count == 0)
        {
            return;
        }

        container.Layers(layers =>
        {
            var isFirst = true;

            foreach (var cell in cells)
            {
                // QuestPDF's layers need one primary layer, so the first cell owns it.
                var layer = isFirst ? layers.PrimaryLayer() : layers.Layer();
                isFirst = false;

                var target = cell.AlignRight ? layer.AlignRight() : layer.AlignLeft();

                target
                    .TranslateX(cell.Bounds.Left, Unit.Millimetre)
                    .Width(cell.Bounds.Width, Unit.Millimetre)
                    .AlignMiddle()
                    .Text(cell.Text)
                    .FontSize(
                        Helper_SharedPrintTablePageRenderer.PointSizeFor(Enum_PrintTextStyle.Body)
                    )
                    .ClampLines(1);
            }
        });
    }
}
