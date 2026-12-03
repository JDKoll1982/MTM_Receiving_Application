using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Helpers;
using MTM_Receiving_Application.Module_Reporting.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PdfColor = QuestPDF.Infrastructure.Color;

namespace MTM_Receiving_Application.Module_Reporting.Services;

/// <summary>
/// Renders the included preview module cards (summary table plus detail rows) into a PDF copy of
/// the end-of-day report.
/// </summary>
public class Service_ReportingPdf : IService_ReportingPdf
{
    private const string CardBorder = "#C8D6E5";
    private const string HeaderText = "#1F2937";
    private const string MutedText = "#5B6B7C";
    private const string StripeBackground = "#F5F8FB";
    private const string GrandTotalBackground = "#E8EFF5";
    private const string PillBackground = "#E4EEF5";
    private const string GroupDivider = "#93A7B8";
    private const string DefaultFontFamily = "Segoe UI";
    private const int ImageCardsPerRow = 2;

    static Service_ReportingPdf()
    {
        // QuestPDF requires an explicit license selection; MTM qualifies for the community
        // license (under $1M USD annual revenue).
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private readonly IService_LoggingUtility _logger;

    public Service_ReportingPdf(IService_LoggingUtility logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task<Model_Dao_Result<string>> CreateReportPdfAsync(
        IReadOnlyList<Model_ReportingPreviewModuleCard> previewModuleCards,
        string documentTitle,
        DateTime generatedAt,
        string generatedBy,
        string filePath,
        CancellationToken cancellationToken = default
    )
    {
        if (previewModuleCards is null)
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure<string>("Report data cannot be null.")
            );
        }

        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure<string>("A destination file path is required.")
            );
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            Document
                .Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(18);
                        page.DefaultTextStyle(style =>
                            style
                                .FontFamily(DefaultFontFamily)
                                .FontSize(8)
                                .DisableFontFeature(FontFeatures.StandardLigatures)
                        );

                        page.Header().Element(header => ComposeHeader(header, documentTitle));
                        page.Content()
                            .Element(content => ComposeContent(content, previewModuleCards));
                        page.Footer()
                            .Element(footer => ComposeFooter(footer, generatedAt, generatedBy));
                    });
                })
                .GeneratePdf(filePath);

            _logger.LogInfo(
                $"Report PDF created: {filePath} ({previewModuleCards.Count} module sections)"
            );

            return Task.FromResult(Model_Dao_Result_Factory.Success(filePath));
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Error creating report PDF: {ex.Message}",
                ex,
                nameof(Service_ReportingPdf)
            );

            return Task.FromResult(
                Model_Dao_Result_Factory.Failure<string>(
                    $"Failed to create the report PDF: {ex.Message}",
                    ex
                )
            );
        }
    }

    private static void ComposeHeader(IContainer container, string documentTitle)
    {
        container
            .PaddingBottom(6)
            .BorderBottom(1)
            .BorderColor(CardBorder)
            .Text(string.IsNullOrWhiteSpace(documentTitle) ? "End of Day Report" : documentTitle)
            .FontSize(14)
            .SemiBold()
            .FontColor(HeaderText);
    }

    private static void ComposeContent(
        IContainer container,
        IReadOnlyList<Model_ReportingPreviewModuleCard> previewModuleCards
    )
    {
        container.Column(column =>
        {
            column.Spacing(10);

            if (previewModuleCards.Count == 0)
            {
                column.Item().Text("No report data to display.").FontColor(MutedText);
                return;
            }

            foreach (var previewModuleCard in previewModuleCards)
            {
                if (!ReferenceEquals(previewModuleCard, previewModuleCards[0]))
                {
                    // Each module starts its own page so a section band never lands alone at the
                    // bottom of a page with nothing under it.
                    column.Item().PageBreak();
                }

                column.Item().Element(item => ComposeModuleSection(item, previewModuleCard));
            }
        });
    }

    private static void ComposeModuleSection(
        IContainer container,
        Model_ReportingPreviewModuleCard previewModuleCard
    )
    {
        var (accentBackground, accentForeground) = Helper_ReportingModuleAccent.GetAccent(
            previewModuleCard.ModuleName
        );

        container
            .Border(1)
            .BorderColor(CardBorder)
            .Column(section =>
            {
                section
                    .Item()
                    .Background(PdfColor.FromHex(accentBackground))
                    .PaddingVertical(4)
                    .PaddingHorizontal(6)
                    .Text(BuildSectionTitle(previewModuleCard))
                    .FontSize(10)
                    .SemiBold()
                    .FontColor(PdfColor.FromHex(accentForeground));

                section
                    .Item()
                    .Padding(6)
                    .Column(body =>
                    {
                        body.Spacing(6);

                        var summaryTable = previewModuleCard.SummaryTable;

                        if (summaryTable.Cards.Count > 0)
                        {
                            body.Item().Text("Summary").SemiBold().FontColor(HeaderText);
                            body.Item()
                                .Element(item =>
                                    ComposeKpiCards(
                                        item,
                                        summaryTable.Cards,
                                        accentBackground,
                                        accentForeground
                                    )
                                );
                        }
                        else if (
                            (previewModuleCard.ShowsSummaryTable || IsDunnage(previewModuleCard))
                            && summaryTable.Rows.Count > 0
                        )
                        {
                            body.Item()
                                .Element(item =>
                                    ComposeSummaryTable(
                                        item,
                                        summaryTable,
                                        string.IsNullOrWhiteSpace(summaryTable.Title)
                                            ? "Summary"
                                            : summaryTable.Title,
                                        accentBackground,
                                        accentForeground
                                    )
                                );

                            if (!string.IsNullOrWhiteSpace(summaryTable.TotalsText))
                            {
                                body.Item()
                                    .Text(summaryTable.TotalsText)
                                    .SemiBold()
                                    .FontColor(HeaderText);
                            }
                        }

                        body.Item().Text("Detailed Activity").SemiBold().FontColor(HeaderText);

                        if (!string.IsNullOrWhiteSpace(previewModuleCard.DetailSection.Description))
                        {
                            body.Item()
                                .Text(previewModuleCard.DetailSection.Description)
                                .FontSize(7)
                                .FontColor(MutedText);
                        }

                        body.Item()
                            .Text("Every row for the report date range, one row per transaction.")
                            .FontSize(7)
                            .FontColor(MutedText);

                        body.Item().Element(item => ComposeDetailTable(item, previewModuleCard));

                        var imageCards = previewModuleCard.BuildImageCards();
                        if (imageCards.Count > 0)
                        {
                            body.Item().Element(item => ComposeImageCards(item, imageCards));
                        }
                    });
            });
    }

    private static void ComposeKpiCards(
        IContainer container,
        IReadOnlyList<Model_ReportSummaryCard> cards,
        string accentBackground,
        string accentForeground
    )
    {
        container.Row(row =>
        {
            row.Spacing(8);

            foreach (var card in cards)
            {
                row.RelativeItem()
                    .ShowEntire()
                    .Border(1)
                    .BorderColor(PdfColor.FromHex(CardBorder))
                    .Background(
                        PdfColor.FromHex(card.IsGrandTotal ? accentBackground : "#FFFFFF")
                    )
                    .Padding(8)
                    .Column(column =>
                    {
                        column.Spacing(2);
                        column.Item()
                            .Text(card.Label)
                            .FontSize(7)
                            .SemiBold()
                            .FontColor(
                                PdfColor.FromHex(card.IsGrandTotal ? accentForeground : MutedText)
                            );
                        column.Item()
                            .Text(card.Value)
                            .FontSize(13)
                            .SemiBold()
                            .FontColor(
                                PdfColor.FromHex(card.IsGrandTotal ? accentForeground : HeaderText)
                            );

                        if (!string.IsNullOrWhiteSpace(card.Detail))
                        {
                            column.Item()
                                .Text(card.Detail)
                                .FontSize(7)
                                .FontColor(
                                    PdfColor.FromHex(
                                        card.IsGrandTotal ? accentForeground : MutedText
                                    )
                                );
                        }
                    });
            }
        });
    }

    private static void ComposeSummaryTable(
        IContainer container,
        Model_ReportSummaryTable summaryTable,
        string title,
        string accentBackground,
        string accentForeground
    )
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var column in summaryTable.Columns)
                {
                    columns.RelativeColumn((float)Math.Max(column.Width, 60d));
                }
            });

            table.Header(header =>
            {
                header
                    .Cell()
                    .ColumnSpan((uint)summaryTable.Columns.Count)
                    .PaddingBottom(2)
                    .Text(title)
                    .SemiBold()
                    .FontColor(HeaderText);

                for (var columnIndex = 0; columnIndex < summaryTable.Columns.Count; columnIndex++)
                {
                    var column = summaryTable.Columns[columnIndex];
                    var headerCell = header
                        .Cell()
                        .Background(PdfColor.FromHex(accentBackground))
                        .Padding(3);

                    if (columnIndex > 0)
                    {
                        headerCell = headerCell.AlignRight();
                    }

                    headerCell.Text(column.Header).SemiBold().FontColor(PdfColor.FromHex(accentForeground));
                }
            });

            for (var rowIndex = 0; rowIndex < summaryTable.Rows.Count; rowIndex++)
            {
                var row = summaryTable.Rows[rowIndex];

                if (row.IsGrandTotal && rowIndex > 0)
                {
                    // A spanning cell keeps the total rule continuous across every column.
                    table
                        .Cell()
                        .ColumnSpan((uint)summaryTable.Columns.Count)
                        .Background(PdfColor.FromHex(accentBackground))
                        .Height(1.2f);
                }

                for (var cellIndex = 0; cellIndex < row.Cells.Count; cellIndex++)
                {
                    var cell = row.Cells[cellIndex];
                    var value = cellIndex == 0 ? cell.Value : FormatDisplayNumber(cell.Value);

                    var cellContainer = table
                        .Cell()
                        .Background(
                            PdfColor.FromHex(
                                row.IsGrandTotal
                                    ? GrandTotalBackground
                                    : rowIndex % 2 == 1
                                        ? StripeBackground
                                        : "#FFFFFF"
                            )
                        )
                        .BorderBottom(1)
                        .BorderColor(PdfColor.FromHex(CardBorder))
                        .Padding(3);

                    var textContainer = cellIndex > 0 ? cellContainer.AlignRight() : cellContainer;

                    if (row.IsGrandTotal)
                    {
                        textContainer
                            .Text(value)
                            .SemiBold()
                            .FontColor(PdfColor.FromHex(HeaderText));
                    }
                    else
                    {
                        textContainer.Text(value).FontColor(PdfColor.FromHex(HeaderText));
                    }
                }
            }
        });
    }

    private static void ComposeDetailTable(
        IContainer container,
        Model_ReportingPreviewModuleCard previewModuleCard
    )
    {
        var includedColumns = previewModuleCard.IncludedColumns.ToList();
        if (includedColumns.Count == 0)
        {
            container.Text("No detail columns selected for this module.").FontColor(MutedText);
            return;
        }

        var (accentBackground, accentForeground) = Helper_ReportingModuleAccent.GetAccent(
            previewModuleCard.ModuleName
        );

        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var includedColumn in includedColumns)
                {
                    columns.RelativeColumn((float)Math.Max(includedColumn.Width, 50d));
                }
            });

            table.Header(header =>
            {
                foreach (var includedColumn in includedColumns)
                {
                    var headerCell = header
                        .Cell()
                        .Background(PdfColor.FromHex(accentBackground))
                        .Padding(3);

                    if (includedColumn.IsNumeric)
                    {
                        headerCell = headerCell.AlignRight();
                    }

                    headerCell
                        .Text(includedColumn.Header)
                        .SemiBold()
                        .FontColor(PdfColor.FromHex(accentForeground));
                }
            });

            var detailRows = previewModuleCard.BuildRowByRowPreviewRows();

            for (var rowIndex = 0; rowIndex < detailRows.Count; rowIndex++)
            {
                var previewRow = detailRows[rowIndex];

                if (previewRow.StartsNewGroup)
                {
                    // A single spanning cell keeps the PO divider unbroken; per-cell top borders
                    // are drawn inside the cell padding and leave gaps at every column edge.
                    table
                        .Cell()
                        .ColumnSpan((uint)includedColumns.Count)
                        .Background(PdfColor.FromHex(GroupDivider))
                        .Height(1.5f);
                }

                for (var index = 0; index < includedColumns.Count; index++)
                {
                    var includedColumn = includedColumns[index];
                    var value =
                        index < previewRow.Cells.Count
                            ? previewRow.Cells[index].Value
                            : string.Empty;
                    var isNumeric =
                        index < previewRow.Cells.Count && previewRow.Cells[index].IsNumeric;
                    var displayValue = isNumeric ? FormatDisplayNumber(value) : value;

                    var cell = table
                        .Cell()
                        .Background(
                            PdfColor.FromHex(rowIndex % 2 == 1 ? StripeBackground : "#FFFFFF")
                        )
                        .BorderBottom(1)
                        .BorderColor(PdfColor.FromHex(CardBorder))
                        .Padding(3);

                    if (IsPillColumn(includedColumn.Key) && displayValue.Length is > 0 and <= 24)
                    {
                        cell.Row(row =>
                            row.AutoItem()
                                .Background(PdfColor.FromHex(PillBackground))
                                .CornerRadius(4)
                                .PaddingHorizontal(4)
                                .PaddingVertical(1)
                                .Text(displayValue)
                                .FontColor(PdfColor.FromHex(HeaderText))
                        );
                    }
                    else if (isNumeric)
                    {
                        cell.AlignRight().Text(displayValue).FontColor(PdfColor.FromHex(HeaderText));
                    }
                    else
                    {
                        cell.Text(displayValue).FontColor(PdfColor.FromHex(HeaderText));
                    }
                }
            }
        });
    }

    private static bool IsPillColumn(string columnKey) =>
        columnKey == nameof(Model_ReportRow.Location)
        || columnKey == nameof(Model_ReportRow.DisplayLocation);

    private static string FormatDisplayNumber(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        return decimal.TryParse(
            value,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var number
        )
            ? number.ToString("#,##0.##", CultureInfo.InvariantCulture)
            : value;
    }

    private static bool IsDunnage(Model_ReportingPreviewModuleCard previewModuleCard) =>
        previewModuleCard.ModuleName.Equals("Dunnage", StringComparison.OrdinalIgnoreCase);

    private static void ComposeImageCards(
        IContainer container,
        IReadOnlyList<Model_ReportingPreviewImageCard> imageCards
    )
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                for (var index = 0; index < ImageCardsPerRow; index++)
                {
                    columns.RelativeColumn();
                }
            });

            // The gallery title lives in the table header so it can never be stranded at the
            // bottom of a page without its cards, and it repeats on continued pages.
            table.Header(header =>
            {
                header
                    .Cell()
                    .ColumnSpan((uint)ImageCardsPerRow)
                    .Text("Item Images")
                    .SemiBold()
                    .FontColor(HeaderText);
                header
                    .Cell()
                    .ColumnSpan((uint)ImageCardsPerRow)
                    .PaddingBottom(2)
                    .Text("Parts with a stored photo, one card per part.")
                    .FontSize(7)
                    .FontColor(MutedText);
            });

            for (var rowStart = 0; rowStart < imageCards.Count; rowStart += ImageCardsPerRow)
            {
                for (var columnIndex = 0; columnIndex < ImageCardsPerRow; columnIndex++)
                {
                    var cardIndex = rowStart + columnIndex;
                    if (cardIndex >= imageCards.Count)
                    {
                        table.Cell().Text(string.Empty);
                        continue;
                    }

                    table
                        .Cell()
                        .ShowEntire()
                        .Element(cell => ComposeImageCard(cell, imageCards[cardIndex]));
                }
            }
        });
    }

    private static void ComposeImageCard(
        IContainer container,
        Model_ReportingPreviewImageCard imageCard
    )
    {
        container
            .Padding(4)
            .Border(1)
            .BorderColor(CardBorder)
            .Column(card =>
            {
                card.Spacing(3);

                var imageBytes = TryReadImageBytes(imageCard.ImagePath);
                if (imageBytes is not null)
                {
                    card.Item().AlignCenter().Height(82).Image(imageBytes).FitArea();
                }

                card.Item()
                    .Table(fields =>
                    {
                        fields.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        var fieldCount = imageCard.Fields.Count;
                        for (var index = 0; index < fieldCount; index += 2)
                        {
                            AddImageCardField(fields.Cell(), imageCard.Fields[index]);

                            if (index + 1 < fieldCount)
                            {
                                AddImageCardField(fields.Cell(), imageCard.Fields[index + 1]);
                            }
                            else
                            {
                                fields.Cell().Text(string.Empty);
                            }
                        }
                    });
            });
    }

    private static void AddImageCardField(
        QuestPDF.Elements.Table.ITableCellContainer cell,
        Model_ReportingPreviewImageField field
    )
    {
        cell.PaddingBottom(2)
            .Column(fieldColumn =>
            {
                fieldColumn
                    .Item()
                    .Text(field.Header)
                    .FontSize(6)
                    .FontColor(PdfColor.FromHex(MutedText));
                fieldColumn
                    .Item()
                    .Text(field.Value)
                    .FontSize(7.5f)
                    .FontColor(PdfColor.FromHex(HeaderText));
            });
    }

    private static byte[]? TryReadImageBytes(string? imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
        {
            return null;
        }

        try
        {
            return File.Exists(imagePath) ? File.ReadAllBytes(imagePath) : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void ComposeFooter(
        IContainer container,
        DateTime generatedAt,
        string generatedBy
    )
    {
        var timestamp = generatedAt.ToString("M/d/yyyy h:mm tt", CultureInfo.InvariantCulture);
        var user = string.IsNullOrWhiteSpace(generatedBy) ? Environment.UserName : generatedBy;

        container
            .PaddingTop(4)
            .BorderTop(1)
            .BorderColor(CardBorder)
            .Row(row =>
            {
                row.RelativeItem()
                    .Text($"Generated {timestamp} by {user}")
                    .FontSize(7)
                    .FontColor(MutedText);

                row.RelativeItem()
                    .AlignRight()
                    .Text(text =>
                    {
                        text.DefaultTextStyle(style => style.FontSize(7).FontColor(MutedText));
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
            });
    }

    private static string BuildSectionTitle(Model_ReportingPreviewModuleCard previewModuleCard)
    {
        var moduleName = string.IsNullOrWhiteSpace(previewModuleCard.ModuleName)
            ? "Report"
            : previewModuleCard.ModuleName;

        return string.IsNullOrWhiteSpace(previewModuleCard.CardTitle)
            ? $"{moduleName} Report"
            : previewModuleCard.CardTitle;
    }
}
