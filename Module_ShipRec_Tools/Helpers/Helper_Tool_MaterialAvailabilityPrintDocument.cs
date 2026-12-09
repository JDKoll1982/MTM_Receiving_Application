using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;

/// <summary>
/// The Stock &amp; Supply board's report as a table document: the search it was run for, then one section
/// per part with its summary, its locations, its inbound supply and the runs it belongs to.
/// </summary>
/// <remarks>
/// The parts are sections of a flowing document rather than one table, because each part's three lists
/// have different columns. A section that asks for nothing prints nothing, so a part with no inbound
/// supply has no empty inbound table.
/// </remarks>
public static class Helper_Tool_MaterialAvailabilityPrintDocument
{
    /// <summary>Builds the document one print of the board makes.</summary>
    /// <param name="cards">The parts on the board.</param>
    /// <param name="searchLabel">What was searched, for the first line.</param>
    /// <param name="searchTerm">The term that was searched.</param>
    /// <param name="warehouseCode">The warehouse the results came from.</param>
    /// <param name="lookAheadOption">The look-ahead the board was showing, in days.</param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument Create(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string searchLabel,
        string searchTerm,
        string warehouseCode,
        string lookAheadOption
    )
    {
        ArgumentNullException.ThrowIfNull(cards);

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: "Stock & Supply",
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"{(string.IsNullOrWhiteSpace(searchLabel) ? "Search" : searchLabel.Trim())}: "
                    + $"{(string.IsNullOrWhiteSpace(searchTerm) ? "Current results" : searchTerm.Trim())}",
                Style: Enum_PrintTextStyle.Subtitle
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"Warehouse: {(string.IsNullOrWhiteSpace(warehouseCode) ? "all" : warehouseCode)}"
                    + $" · Look ahead: {(string.IsNullOrWhiteSpace(lookAheadOption) ? "30" : lookAheadOption)} days"
                    + $" · {cards.Count} part{(cards.Count == 1 ? string.Empty : "s")}"
            ),
        };

        if (cards.Count == 0)
        {
            blocks.Add(new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: "No material cards to print."));
        }

        foreach (var card in cards)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    StartsNewPage: true,
                    Text: $"{card.PartId} - {card.PartDescription}",
                    Style: Enum_PrintTextStyle.Subtitle
                )
            );

            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: $"{card.QuantitySummaryLabel}: {card.QuantitySummaryDisplay}"
                )
            );
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text:
                        $"Total on hand: {card.TotalPositiveQuantityDisplay} · Locations: {card.LocationCountSummary}"
                )
            );
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: $"Next summary: {card.NextRunSummaryDisplay}"
                )
            );

            if (card.HasCurrentLocations)
            {
                blocks.Add(Section("Locations"));
                blocks.Add(
                    Table(
                        [
                            new Model_PrintColumn("location", "Location", 40f, false),
                            new Model_PrintColumn("qty", "Quantity", 30f, true),
                        ],
                        card.CurrentLocations.Select(location => (IReadOnlyList<string>)
                            [
                                location.LocationId,
                                Number(location.Quantity),
                            ])
                    )
                );
            }

            if (card.HasIncomingDetails)
            {
                blocks.Add(Section("Incoming material"));
                blocks.Add(
                    Table(
                        [
                            new Model_PrintColumn("po", "PO", 28f, false),
                            new Model_PrintColumn("line", "Line", 16f, false),
                            new Model_PrintColumn("vendor", "Vendor", 0f, false),
                            new Model_PrintColumn("date", "Date", 26f, false),
                            new Model_PrintColumn("confidence", "Confidence", 26f, false),
                            new Model_PrintColumn("ordered", "Ordered", 20f, true),
                            new Model_PrintColumn("received", "Received", 20f, true),
                        ],
                        card.IncomingLines.Select(line => (IReadOnlyList<string>)
                            [
                                line.PONumber,
                                line.POLineNumber,
                                line.VendorName,
                                line.DateLabel,
                                line.DeliveryConfidence,
                                Number(line.OrderedQty),
                                Number(line.ReceivedQty),
                            ])
                    )
                );
            }

            if (card.HasAssociatedPartRuns)
            {
                blocks.Add(Section("Associated part runs"));
                blocks.Add(
                    Table(
                        [
                            new Model_PrintColumn("part", "Part", 40f, false),
                            new Model_PrintColumn("description", "Description", 0f, false),
                            new Model_PrintColumn("next", "Next run", 30f, false),
                        ],
                        card.AssociatedPartRuns.Select(run => (IReadOnlyList<string>)
                            [
                                run.AssociatedPartNumber,
                                run.AssociatedPartDescription,
                                run.NextDueToRunDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                                    ?? string.Empty,
                            ])
                    )
                );
            }
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Stock & Supply",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    private static Model_PrintBlock Section(string title) =>
        new(
            Enum_PrintBlockKind.Text,
            Text: title,
            Style: Enum_PrintTextStyle.Body
        );

    /// <summary>
    /// The transaction sheet: the parts grouped by location, with the skids and packages received and the
    /// blank quantity columns an operator writes transfers into. It is a form rather than a report, which
    /// is why its columns differ from the report's.
    /// </summary>
    /// <param name="cards">The parts on the board.</param>
    /// <param name="locationId">The location the sheet is for.</param>
    /// <param name="receivedLabelCounts">Skids and packages received per part, when the counts are known.</param>
    /// <param name="receiptDateRangeLabel">The receipt dates the counts cover, for the heading.</param>
    /// <param name="locationOf">How to read a card's location.</param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument CreateTransactionSheet(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string locationId,
        IReadOnlyDictionary<string, int>? receivedLabelCounts,
        string receiptDateRangeLabel,
        Func<Model_Tool_MaterialAvailabilityCard, string> locationOf
    )
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(locationOf);

        var columns = new List<Model_PrintColumn>
        {
            new("part", "Part Number", 30f, false),
            new("description", "Description", 0f, false),
            new("quantity", "Quantity", 24f, true),
            new("packages", "Skids / pkgs", 18f, true),
        };

        for (var entry = 1; entry <= 8; entry++)
        {
            columns.Add(new Model_PrintColumn($"entry{entry}", $"Qty {entry}", 14f, true));
        }

        columns.Add(new Model_PrintColumn("total", "Total", 16f, true));

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: "Material Availability Transaction Sheet",
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"Location: {(string.IsNullOrWhiteSpace(locationId) ? "all" : locationId)}"
                    + $" · Receipt date range: {receiptDateRangeLabel}",
                Style: Enum_PrintTextStyle.Subtitle
            ),
        };

        var groups = cards
            .GroupBy(locationOf, StringComparer.OrdinalIgnoreCase)
            .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var group in groups)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    StartsNewPage: true,
                    Text: $"Location: {group.Key}",
                    Style: Enum_PrintTextStyle.Subtitle
                )
            );

            var rows = group
                .OrderBy(card => card.PartId, StringComparer.OrdinalIgnoreCase)
                .Select(card =>
                {
                    var cells = new List<string>
                    {
                        card.PartId,
                        string.IsNullOrWhiteSpace(card.PartDescription)
                            ? "Not available"
                            : card.PartDescription,
                        card.QuantitySummaryDisplay,
                        Count(receivedLabelCounts, card.PartId),
                    };

                    for (var entry = 1; entry <= 8; entry++)
                    {
                        cells.Add(string.Empty);
                    }

                    cells.Add(string.Empty);

                    return (IReadOnlyList<string>)cells;
                })
                .ToList();

            blocks.Add(
                new Model_PrintBlock(Enum_PrintBlockKind.Table, Columns: columns, Rows: rows)
            );
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Material Availability Transaction Sheet",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks,
            // Thirteen columns with eight blank quantity columns to write into, so the sheet reads
            // best sideways. A saved setup still wins (FR-007).
            PreferLandscape: true
        );
    }

    private static string Count(IReadOnlyDictionary<string, int>? counts, string partId) =>
        counts is not null && counts.TryGetValue(partId, out var count)
            ? count.ToString(CultureInfo.InvariantCulture)
            : string.Empty;

    /// <summary>
    /// The incoming-material dialog's page: the same part section the board prints, without the lists the
    /// dialog does not show.
    /// </summary>
    /// <param name="card">The part the dialog is about.</param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument CreateIncomingMaterialDetails(
        Model_Tool_MaterialAvailabilityCard card
    )
    {
        ArgumentNullException.ThrowIfNull(card);

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Incoming Material - {card.PartId}",
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"{card.PartId} - {card.PartDescription}",
                Style: Enum_PrintTextStyle.Subtitle
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"Received {card.IncomingRollup.ReceivedQtyDisplay}"
                    + $" · Ordered {card.IncomingRollup.OrderedQtyDisplay}"
                    + $" · Remaining {card.IncomingRollup.RemainingQtyDisplay}"
            ),
        };

        if (!card.HasIncomingDetails)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: "No inbound material found for this part."
                )
            );
        }
        else
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Table,
                    Columns:
                    [
                        new Model_PrintColumn("po", "PO", 28f, false),
                        new Model_PrintColumn("line", "Line", 16f, false),
                        new Model_PrintColumn("vendor", "Vendor", 0f, false),
                        new Model_PrintColumn("date", "Date", 26f, false),
                        new Model_PrintColumn("confidence", "Confidence", 26f, false),
                        new Model_PrintColumn("ordered", "Ordered", 20f, true),
                        new Model_PrintColumn("received", "Received", 20f, true),
                    ],
                    Rows: card
                        .IncomingLines.Select(line => (IReadOnlyList<string>)
                            [
                                line.PONumber,
                                line.POLineNumber,
                                line.VendorName,
                                line.DateLabel,
                                line.DeliveryConfidence,
                                Number(line.OrderedQty),
                                Number(line.ReceivedQty),
                            ])
                        .ToList()
                )
            );
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            $"Incoming Material - {card.PartId}",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    /// <summary>
    /// The work-order details dialog's page: the heading, the two summaries, then one two-column table per
    /// section the dialog shows.
    /// </summary>
    /// <param name="associatedRun">The run the dialog is about.</param>
    /// <param name="sections">The sections, in the order the dialog shows them.</param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument CreateWorkOrderDetails(
        Model_Tool_MaterialAvailabilityAssociatedPartRun associatedRun,
        IReadOnlyList<Model_Tool_MaterialAvailabilityDetailSection> sections
    )
    {
        ArgumentNullException.ThrowIfNull(associatedRun);

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Work Order Details - {associatedRun.WorkOrderDisplay}",
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"{associatedRun.AssociatedPartNumber} - {associatedRun.AssociatedPartDescription}",
                Style: Enum_PrintTextStyle.Subtitle
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Required parts: {associatedRun.RequiredPartsQuantityDisplay}"
            ),
        };

        foreach (var section in sections ?? [])
        {
            blocks.Add(Section(section.Title));

            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Table,
                    Columns:
                    [
                        new Model_PrintColumn("label", "Field", 60f, false),
                        new Model_PrintColumn("value", "Value", 0f, false),
                    ],
                    Rows: section
                        .Fields.Select(field => (IReadOnlyList<string>)[field.Label, field.Value])
                        .ToList()
                )
            );
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            $"Work Order Details - {associatedRun.WorkOrderDisplay}",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    private static Model_PrintBlock Table(
        IReadOnlyList<Model_PrintColumn> columns,
        IEnumerable<IReadOnlyList<string>> rows
    ) =>
        new(
            Enum_PrintBlockKind.Table,
            Columns: columns,
            Rows: rows.ToList()
        );

    private static string Number(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}
