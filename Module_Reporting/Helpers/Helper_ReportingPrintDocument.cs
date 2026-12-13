using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_Reporting.Helpers;

/// <summary>
/// The end-of-day report as a table document: one section per area with its rows, then the photos those
/// rows carry (T089).
/// </summary>
/// <remarks>
/// Photos print one to a line at <see cref="PhotoWidthMm"/> rather than one to a row, so the page count
/// follows the number of photos instead of jumping with every extra column. A report with a few dozen
/// photos adds a few pages, not a few dozen.
/// </remarks>
public static class Helper_ReportingPrintDocument
{
    /// <summary>The width a report photo is drawn at, in millimetres.</summary>
    public const float PhotoWidthMm = 45f;

    /// <summary>The most rows a section prints, so one very long day cannot make the report unreadable.</summary>
    public const int MaximumRowsPerSection = 500;

    /// <summary>
    /// Builds the report's document.
    /// </summary>
    /// <param name="title">The report's title, which names the day it covers.</param>
    /// <param name="sections">The areas and their rows.</param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument Create(
        string title,
        IReadOnlyList<Model_ReportSection> sections
    )
    {
        ArgumentNullException.ThrowIfNull(sections);

        var safeTitle = string.IsNullOrWhiteSpace(title) ? "End of Day Report" : title.Trim();
        var blocks = new List<Model_PrintBlock>
        {
            new(Enum_PrintBlockKind.Text, Text: safeTitle, Style: Enum_PrintTextStyle.Title),
        };

        foreach (var section in sections)
        {
            var rows = (section.Rows ?? []).Take(MaximumRowsPerSection).ToList();

            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    StartsNewPage: true,
                    Text: $"{section.Title} ({rows.Count})",
                    Style: Enum_PrintTextStyle.Subtitle
                )
            );

            if (rows.Count == 0)
            {
                blocks.Add(
                    new Model_PrintBlock(
                        Enum_PrintBlockKind.Text,
                        Text: "Nothing was recorded for this area."
                    )
                );

                continue;
            }

            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Table,
                    Columns:
                    (Model_PrintColumn[])[
                        new Model_PrintColumn("part", "Part", 34f, false),
                        new Model_PrintColumn("description", "Description", 0f, false),
                        new Model_PrintColumn("quantity", "Quantity", 22f, true),
                        new Model_PrintColumn("weight", "Weight", 22f, true),
                        new Model_PrintColumn("lot", "Heat / lot", 30f, false),
                        new Model_PrintColumn("date", "Date", 26f, false),
                        new Model_PrintColumn("employee", "Employee", 20f, false),
                    ],
                    Rows: rows.Select(RowCells).ToList()
                )
            );

            foreach (var photo in rows.Select(row => ReadBytes(row.ImagePath)))
            {
                if (photo is null)
                {
                    continue;
                }

                blocks.Add(
                    new Model_PrintBlock(
                        Enum_PrintBlockKind.Image,
                        Image: photo,
                        WidthMm: PhotoWidthMm
                    )
                );
            }
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            safeTitle,
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    private static IReadOnlyList<string> RowCells(Model_ReportRow row) =>
        (string[])[
            row.PartNumber ?? string.Empty,
            row.PartDescription ?? string.Empty,
            row.Quantity?.ToString("0.##") ?? string.Empty,
            row.WeightLbs?.ToString("0.##") ?? string.Empty,
            row.HeatLotNumber ?? string.Empty,
            (row.TransactionDate ?? row.CreatedDate).ToString("yyyy-MM-dd"),
            row.EmployeeNumber ?? string.Empty,
        ];

    private static byte[]? ReadBytes(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            return File.ReadAllBytes(path);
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
}
