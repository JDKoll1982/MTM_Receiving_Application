using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LiveChartsCore;
using LiveChartsCore.Kernel.Sketches;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using LiveChartsCore.SkiaSharpView.SKCharts;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Reporting.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using SkiaSharp;

namespace MTM_Receiving_Application.Module_LabelPrinting.Helpers;

/// <summary>
/// Builds the printable documents behind the Print Labels document modals from the same data the
/// source tools use.
/// </summary>
public static class Helper_PrintLabels_Documents
{
    private const float ReportPhotoWidthMm = 45f;

    private const string SourceOrderSortKey = "__source_order";

    private static readonly string[] s_defaultReportingColumnKeys =
    (string[])[
        nameof(Model_ReportRow.PartNumber),
        nameof(Model_ReportRow.PartDescription),
        nameof(Model_ReportRow.DisplayQuantity),
        nameof(Model_ReportRow.WeightLbs),
        nameof(Model_ReportRow.HeatLotNumber),
        nameof(Model_ReportRow.CreatedDate),
        nameof(Model_ReportRow.EmployeeNumber),
    ];

    private static readonly Dictionary<
        string,
        (string Header, float WidthMm, bool AlignRight)
    > s_reportingColumns = new(StringComparer.Ordinal)
    {
        [nameof(Model_ReportRow.DisplayPo)] = ("PO / Line", 28f, false),
        [nameof(Model_ReportRow.PONumber)] = ("PO Number", 22f, false),
        [nameof(Model_ReportRow.POLineNumber)] = ("PO Line #", 16f, false),
        [nameof(Model_ReportRow.DisplayPartOrDunnage)] = ("Part / Non-Inventoried Labels", 32f, false),
        [nameof(Model_ReportRow.PartNumber)] = ("Part Number", 26f, false),
        [nameof(Model_ReportRow.PartDescription)] = ("Part Description", 34f, false),
        [nameof(Model_ReportRow.DunnageType)] = ("Non-Inventoried Type", 26f, false),
        [nameof(Model_ReportRow.SpecsCombined)] = ("Specs Combined", 34f, false),
        [nameof(Model_ReportRow.DisplayQuantity)] = ("Quantity", 18f, true),
        [nameof(Model_ReportRow.Quantity)] = ("Raw Quantity", 18f, true),
        [nameof(Model_ReportRow.WeightLbs)] = ("Weight Lbs", 18f, true),
        [nameof(Model_ReportRow.HeatLotNumber)] = ("Heat/Lot", 22f, false),
        [nameof(Model_ReportRow.CreatedDate)] = ("Created Date", 20f, false),
        [nameof(Model_ReportRow.DisplayCreatedAt)] = ("Created At", 24f, false),
        [nameof(Model_ReportRow.DisplayTransactionDate)] = ("Transaction Date", 22f, false),
        [nameof(Model_ReportRow.EmployeeNumber)] = ("Employee", 18f, false),
        [nameof(Model_ReportRow.CreatedByUsername)] = ("Created By", 22f, false),
        [nameof(Model_ReportRow.UserId)] = ("User ID", 24f, false),
        [nameof(Model_ReportRow.ShipmentNumber)] = ("Shipment #", 18f, true),
        [nameof(Model_ReportRow.ReceiverNumber)] = ("Receiver #", 18f, false),
        [nameof(Model_ReportRow.Status)] = ("Status", 20f, false),
        [nameof(Model_ReportRow.PartCount)] = ("Part Count", 18f, true),
        [nameof(Model_ReportRow.DisplayLocation)] = ("Location", 24f, false),
        [nameof(Model_ReportRow.VendorName)] = ("Vendor", 30f, false),
        [nameof(Model_ReportRow.DisplayNotes)] = ("Notes", 34f, false),
        [nameof(Model_ReportRow.LoadNumber)] = ("Load #", 16f, true),
        [nameof(Model_ReportRow.LabelNumber)] = ("Label #", 16f, true),
        [nameof(Model_ReportRow.DisplayLoadsOrSkids)] = ("Loads / Skids", 18f, true),
        [nameof(Model_ReportRow.DisplayUnitsPerSkid)] = ("Units Per Skid", 22f, false),
        [nameof(Model_ReportRow.PackagesPerLoad)] = ("Packages/Load", 18f, true),
        [nameof(Model_ReportRow.PackageTypeName)] = ("Package Type", 20f, false),
        [nameof(Model_ReportRow.WeightPerPackage)] = ("Weight/Package", 20f, true),
        [nameof(Model_ReportRow.PoStatus)] = ("PO Status", 18f, false),
        [nameof(Model_ReportRow.DisplayPoDueDate)] = ("PO Due Date", 20f, false),
        [nameof(Model_ReportRow.QtyOrdered)] = ("Qty Ordered", 18f, true),
        [nameof(Model_ReportRow.UnitOfMeasure)] = ("UOM", 12f, false),
        [nameof(Model_ReportRow.RemainingQuantity)] = ("Remaining Qty", 20f, true),
        [nameof(Model_ReportRow.IsNonPOItem)] = ("Non-PO", 12f, false),
        [nameof(Model_ReportRow.IsQualityHoldRequired)] = ("Quality Hold Required", 24f, false),
        [nameof(Model_ReportRow.IsQualityHoldAcknowledged)] = ("Quality Hold Ack", 22f, false),
        [nameof(Model_ReportRow.QualityHoldRestrictionType)] = ("Quality Hold Type", 26f, false),
        [nameof(Model_ReportRow.PartSkidTotal)] = ("Part Skid Total", 20f, true),
        [nameof(Model_ReportRow.CoilsOnSkid)] = ("Coils/Skid", 16f, true),
        [nameof(Model_ReportRow.QuantityPerSkid)] = ("Qty/Skid", 16f, true),
        [nameof(Model_ReportRow.ReceivedSkidCount)] = ("Received Skids", 18f, true),
        [nameof(Model_ReportRow.SourceModule)] = ("Source Module", 20f, false),
        [nameof(Model_ReportRow.Id)] = ("ID", 24f, false),
    };

    /// <summary>
    /// Builds the End of Day Report document, applying the saved Reporting row display mode,
    /// per-module column selection, and per-module sort.
    /// </summary>
    /// <param name="title">The report title.</param>
    /// <param name="sections">The area sections loaded for the date range.</param>
    /// <param name="settings">The saved Reporting preview settings, or null for defaults.</param>
    /// <returns>The document ready for the shared print preview.</returns>
    public static Model_PrintDocument CreateEndOfDayReportDocument(
        string title,
        IReadOnlyList<Model_ReportSection> sections,
        Model_ReportingPreviewSettings? settings
    )
    {
        ArgumentNullException.ThrowIfNull(sections);

        var safeTitle = string.IsNullOrWhiteSpace(title) ? "End of Day Report" : title.Trim();
        var rowDisplayMode =
            settings?.RowDisplayMode ?? Enum_ReportingPreviewRowDisplayMode.RawRows;
        var moduleSettings = settings?.ModuleSettings;
        var blocks = new List<Model_PrintBlock>
        {
            new(Enum_PrintBlockKind.Text, Text: safeTitle, Style: Enum_PrintTextStyle.Title),
        };

        foreach (var section in sections)
        {
            var sourceRows = (section.Rows ?? []).ToList();
            var shapedRows = ApplyRowDisplayMode(sourceRows, rowDisplayMode).ToList();
            var moduleSettingsEntry = FindModuleSettings(moduleSettings, section.ModuleName);

            if (moduleSettingsEntry is not null)
            {
                shapedRows = SortRows(
                        shapedRows,
                        moduleSettingsEntry.SelectedSortOptionKey,
                        moduleSettingsEntry.SelectedSortDirection
                    )
                    .ToList();
            }

            var columnKeys = ResolveColumnKeys(shapedRows, moduleSettingsEntry);

            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    StartsNewPage: true,
                    Text: $"{section.Title} ({shapedRows.Count})",
                    Style: Enum_PrintTextStyle.Subtitle
                )
            );

            if (shapedRows.Count == 0)
            {
                blocks.Add(
                    new Model_PrintBlock(
                        Enum_PrintBlockKind.Text,
                        Text: "Nothing was recorded for this area."
                    )
                );
                continue;
            }

            var printedRows = shapedRows.Take(500).ToList();
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Table,
                    Columns: columnKeys
                        .Select(key =>
                        {
                            var (header, widthMm, alignRight) = ResolveColumn(key);
                            return new Model_PrintColumn(key, header, widthMm, alignRight);
                        })
                        .ToList(),
                    Rows: printedRows
                        .Select(row =>
                            (IReadOnlyList<string>)
                                columnKeys.Select(key => row.GetColumnValue(key)).ToList()
                        )
                        .ToList()
                )
            );

            foreach (var row in printedRows)
            {
                var photo = ReadBytes(row.ImagePath);
                if (photo is null)
                {
                    continue;
                }

                blocks.Add(
                    new Model_PrintBlock(
                        Enum_PrintBlockKind.Image,
                        Image: photo,
                        WidthMm: ReportPhotoWidthMm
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

    /// <summary>
    /// Collapses rows according to the saved row display mode, summing quantities and weights per group.
    /// </summary>
    /// <param name="rows">The section's source rows.</param>
    /// <param name="mode">The saved row display mode.</param>
    /// <returns>The rows to print.</returns>
    public static IReadOnlyList<Model_ReportRow> ApplyRowDisplayMode(
        IReadOnlyList<Model_ReportRow> rows,
        Enum_ReportingPreviewRowDisplayMode mode
    )
    {
        ArgumentNullException.ThrowIfNull(rows);

        if (mode == Enum_ReportingPreviewRowDisplayMode.RawRows || rows.Count == 0)
        {
            return rows.ToList();
        }

        var perDay =
            mode
                is Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay
                    or Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersPerDay;
        var includeLot =
            mode
                is Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersEntireDateRange
                    or Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersPerDay;

        var groups = rows.GroupBy(row =>
            CreateGroupKey(row, perDay, includeLot)
        );

        var ordered = mode switch
        {
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersEntireDateRange =>
                groups.OrderBy(group => group.Key.Part, StringComparer.OrdinalIgnoreCase),
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersEntireDateRange =>
                groups
                    .OrderBy(group => group.Key.Part, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(group => group.Key.Lot, StringComparer.OrdinalIgnoreCase),
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay => groups
                .OrderBy(group => group.Key.Day)
                .ThenBy(group => group.Key.Part, StringComparer.OrdinalIgnoreCase),
            _ => groups
                .OrderBy(group => group.Key.Day)
                .ThenBy(group => group.Key.Part, StringComparer.OrdinalIgnoreCase)
                .ThenBy(group => group.Key.Lot, StringComparer.OrdinalIgnoreCase),
        };

        return ordered.Select(group => MergeGroup(group.ToList())).ToList();
    }

    /// <summary>Sorts rows by a saved Reporting column key.</summary>
    /// <param name="rows">The rows to sort.</param>
    /// <param name="sortOptionKey">The saved column key, or the source-order marker.</param>
    /// <param name="direction">The saved direction.</param>
    /// <returns>The ordered rows.</returns>
    public static IReadOnlyList<Model_ReportRow> SortRows(
        IReadOnlyList<Model_ReportRow> rows,
        string? sortOptionKey,
        Enum_ReportingPreviewSortDirection direction
    )
    {
        ArgumentNullException.ThrowIfNull(rows);

        if (
            rows.Count < 2
            || string.IsNullOrWhiteSpace(sortOptionKey)
            || string.Equals(sortOptionKey, SourceOrderSortKey, StringComparison.Ordinal)
        )
        {
            return rows.ToList();
        }

        var comparer = Comparer<Model_ReportRow>.Create(
            (left, right) => CompareRows(left, right, sortOptionKey)
        );
        var ordered =
            direction == Enum_ReportingPreviewSortDirection.Descending
                ? rows.OrderByDescending(row => row, comparer)
                : rows.OrderBy(row => row, comparer);

        return ordered.ToList();
    }

    private static int CompareRows(Model_ReportRow left, Model_ReportRow right, string columnKey) =>
        columnKey switch
        {
            nameof(Model_ReportRow.CreatedDate) => left.CreatedDate.CompareTo(right.CreatedDate),
            nameof(Model_ReportRow.CreatedAt) or nameof(Model_ReportRow.DisplayCreatedAt) =>
                CompareNullableDateTime(left.CreatedAt, right.CreatedAt),
            nameof(Model_ReportRow.TransactionDate)
            or nameof(Model_ReportRow.DisplayTransactionDate) => CompareNullableDateTime(
                left.TransactionDate,
                right.TransactionDate
            ),
            nameof(Model_ReportRow.PoDueDate) or nameof(Model_ReportRow.DisplayPoDueDate) =>
                CompareNullableDateTime(left.PoDueDate, right.PoDueDate),
            nameof(Model_ReportRow.Quantity) or nameof(Model_ReportRow.DisplayQuantity) =>
                CompareNullableDecimal(left.Quantity, right.Quantity),
            nameof(Model_ReportRow.WeightLbs) => CompareNullableDecimal(left.WeightLbs, right.WeightLbs),
            nameof(Model_ReportRow.QtyOrdered) => CompareNullableDecimal(left.QtyOrdered, right.QtyOrdered),
            nameof(Model_ReportRow.WeightPerPackage) => CompareNullableDecimal(
                left.WeightPerPackage,
                right.WeightPerPackage
            ),
            nameof(Model_ReportRow.PartCount) => CompareNullableInt(left.PartCount, right.PartCount),
            nameof(Model_ReportRow.RemainingQuantity) => CompareNullableInt(
                left.RemainingQuantity,
                right.RemainingQuantity
            ),
            nameof(Model_ReportRow.PartSkidTotal) => CompareNullableInt(
                left.PartSkidTotal,
                right.PartSkidTotal
            ),
            nameof(Model_ReportRow.ReceivedSkidCount) => CompareNullableInt(
                left.ReceivedSkidCount,
                right.ReceivedSkidCount
            ),
            nameof(Model_ReportRow.LoadNumber) => CompareNullableInt(left.LoadNumber, right.LoadNumber),
            nameof(Model_ReportRow.LabelNumber) => CompareNullableInt(
                left.LabelNumber,
                right.LabelNumber
            ),
            nameof(Model_ReportRow.ShipmentNumber) => CompareNullableInt(
                left.ShipmentNumber,
                right.ShipmentNumber
            ),
            nameof(Model_ReportRow.PackagesPerLoad) => CompareNullableInt(
                left.PackagesPerLoad,
                right.PackagesPerLoad
            ),
            nameof(Model_ReportRow.QuantityPerSkid) => CompareNullableInt(
                left.QuantityPerSkid,
                right.QuantityPerSkid
            ),
            nameof(Model_ReportRow.IsNonPOItem) => left.IsNonPOItem.CompareTo(right.IsNonPOItem),
            nameof(Model_ReportRow.IsQualityHoldRequired) => left
                .IsQualityHoldRequired.CompareTo(right.IsQualityHoldRequired),
            nameof(Model_ReportRow.IsQualityHoldAcknowledged) => left
                .IsQualityHoldAcknowledged.CompareTo(right.IsQualityHoldAcknowledged),
            _ => string.Compare(
                left.GetColumnValue(columnKey),
                right.GetColumnValue(columnKey),
                StringComparison.OrdinalIgnoreCase
            ),
        };

    private static int CompareNullableDateTime(DateTime? left, DateTime? right) =>
        Nullable.Compare(left, right);

    private static int CompareNullableDecimal(decimal? left, decimal? right) =>
        Nullable.Compare(left, right);

    private static int CompareNullableInt(int? left, int? right) => Nullable.Compare(left, right);

    /// <summary>Builds the Delivery Schedule document with the same thirteen columns as the tool.</summary>
    /// <param name="from">The first date included, or null for all dates.</param>
    /// <param name="to">The last date included, or null for all dates.</param>
    /// <param name="rows">The matching schedule lines.</param>
    /// <returns>The document ready for the shared print preview.</returns>
    public static Model_PrintDocument CreateDeliveryScheduleDocument(
        DateTimeOffset? from,
        DateTimeOffset? to,
        IReadOnlyList<Model_Tool_DeliveryScheduleLine> rows
    )
    {
        ArgumentNullException.ThrowIfNull(rows);

        var rangeLabel =
            from is not null && to is not null
                ? $"{from.Value.Date:MM/dd/yyyy} - {to.Value.Date:MM/dd/yyyy}"
                : "All dates";

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: "Delivery Schedule",
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Date Range: {rangeLabel} · Rows: {rows.Count}",
                Style: Enum_PrintTextStyle.Subtitle
            ),
            new(
                Enum_PrintBlockKind.Table,
                Columns:
                (Model_PrintColumn[])[
                    new("po", "PO Number", 22f, false),
                    new("vendor", "Vendor", 22f, false),
                    new("poDesired", "PO Desired", 13f, false),
                    new("poPromise", "PO Promise", 13f, false),
                    new("part", "Part Number", 22f, false),
                    new("orderQty", "Order Qty", 11f, true),
                    new("receivedQty", "Received Qty", 12f, true),
                    new("remainingQty", "Remaining Qty", 12f, true),
                    new("lineDesired", "Line Desired", 13f, false),
                    new("linePromise", "Line Promise", 13f, false),
                    new("poStatus", "PO Status", 12f, false),
                    new("lineStatus", "Line Status", 12f, false),
                    new("receivedBy", "Received By", 12f, false),
                ],
                Rows: rows.Select(row =>
                        (IReadOnlyList<string>)
                            (string[])[
                                row.PoNumber,
                                row.VendorName,
                                row.PoDesiredDateText,
                                row.PoPromiseDateText,
                                row.PartNumber,
                                row.OrderQtyText,
                                row.ReceivedQtyText,
                                row.RemainingQtyText,
                                row.LineDesiredDateText,
                                row.LinePromiseDateText,
                                row.PoStatus,
                                row.LineStatus,
                                row.ReceivedBy,
                            ]
                    )
                    .ToList()
            ),
        };

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Delivery Schedule",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks,
            PreferLandscape: true
        );
    }

    /// <summary>
    /// Builds the Receiving Analytics report document with its summary lines and headless chart.
    /// </summary>
    /// <param name="input">The modal inputs describing dates, mode, period, and scopes.</param>
    /// <param name="points">The active points for the chosen mode.</param>
    /// <param name="stats">The computed summary stats.</param>
    /// <returns>The document ready for the shared print preview.</returns>
    public static Model_PrintDocument CreateReceivingAnalyticsDocument(
        Model_PrintLabels_ReceivingAnalyticsInput input,
        IReadOnlyList<Model_Tool_ReceivingAnalyticsPoint> points,
        Model_Tool_ReceivingAnalyticsStats stats
    )
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(stats);

        var rangeLabel =
            $"{input.FromDate?.Date:MM/dd/yyyy} - {input.ToDate?.Date:MM/dd/yyyy}";
        var viewMode = input.IsIncoming ? "Incoming" : "History";
        var chartImage = RenderAnalyticsChart(
            points,
            input.Period,
            input.ScopeParts,
            input.ScopeCoils,
            input.ScopeFlat,
            input.ScopeOutside,
            input.ScopeUninventoried
        );

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: "Receiving Analytics",
                Style: Enum_PrintTextStyle.Title
            ),
            new(Enum_PrintBlockKind.Text, Text: $"Date Range: {rangeLabel}"),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"View Mode: {viewMode} · View Period: {input.Period}"
            ),
            new(Enum_PrintBlockKind.Text, Text: $"Total Lines: {stats.TotalLines:N0}"),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Avg/Day: {stats.AvgPerDay:N1} · Peak Day: {stats.PeakDay:N0}"
            ),
        };

        if (chartImage is not null)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Image,
                    Image: chartImage,
                    WidthMm: 170f,
                    Caption: $"Receiving Analytics — {rangeLabel}"
                )
            );
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Receiving Analytics",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    /// <summary>Builds the Stock &amp; Supply Report part dossier as a block document.</summary>
    /// <param name="cards">The board cards for the search.</param>
    /// <param name="searchLabel">What the search was by.</param>
    /// <param name="searchTerm">The term searched.</param>
    /// <param name="warehouseCode">The warehouse the results came from.</param>
    /// <param name="lookAheadOption">The highlight window.</param>
    /// <returns>The document ready for the shared print preview.</returns>
    public static Model_PrintDocument CreatePartDossierDocument(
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
                Text: Helper_Tool_MaterialAvailabilityPartDossier.ReportTitle,
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"Search: {searchTerm} | By: {searchLabel} | Scope: {warehouseCode}"
                    + $" | Filter: look ahead {lookAheadOption} days"
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Printed {DateTime.Now:yyyy-MM-dd HH:mm} · {cards.Count} part(s)"
            ),
        };

        foreach (var card in cards)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    StartsNewPage: true,
                    Text: $"{card.PartId} — {card.DescriptionDisplay}",
                    Style: Enum_PrintTextStyle.Subtitle
                )
            );
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text:
                        $"Total on hand: {card.TotalPositiveQuantityDisplay}"
                        + $" · Incoming: ordered {card.IncomingRollup.OrderedQtyDisplay},"
                        + $" received {card.IncomingRollup.ReceivedQtyDisplay},"
                        + $" remaining {card.IncomingRollup.RemainingQtyDisplay}"
                )
            );
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: card.NextDateSummary
                )
            );

            if (card.HasCurrentLocations)
            {
                blocks.Add(
                    new Model_PrintBlock(
                        Enum_PrintBlockKind.Table,
                        Columns:
                        (Model_PrintColumn[])[
                            new("location", "Location", 0f, false),
                            new("quantity", "Quantity", 30f, true),
                        ],
                        Rows: card
                            .CurrentLocations.Select(location =>
                                (IReadOnlyList<string>)
                                    (string[])[location.LocationLabel, location.QuantityDisplay]
                            )
                            .ToList()
                    )
                );
            }

            if (card.HasIncomingDetails)
            {
                blocks.Add(
                    new Model_PrintBlock(
                        Enum_PrintBlockKind.Table,
                        Columns:
                        (Model_PrintColumn[])[
                            new("po", "PO", 22f, false),
                            new("line", "Line", 12f, false),
                            new("vendor", "Vendor", 0f, false),
                            new("date", "Date", 20f, false),
                            new("ordered", "Ordered", 16f, true),
                            new("received", "Received", 16f, true),
                            new("remaining", "Remaining", 16f, true),
                        ],
                        Rows: card
                            .IncomingLines.Select(line =>
                                (IReadOnlyList<string>)
                                    (string[])[
                                        line.PONumber,
                                        line.POLineNumber,
                                        line.VendorName,
                                        line.DateDisplay,
                                        line.OrderedQtyDisplay,
                                        line.ReceivedQtyDisplay,
                                        line.RemainingQtyDisplay,
                                    ]
                            )
                            .ToList()
                    )
                );
            }

            if (card.HasAssociatedPartRuns)
            {
                blocks.Add(
                    new Model_PrintBlock(
                        Enum_PrintBlockKind.Table,
                        Columns:
                        (Model_PrintColumn[])[
                            new("workOrder", "Work Order", 22f, false),
                            new("part", "Associated Part", 26f, false),
                            new("due", "Next Due", 20f, false),
                            new("status", "Status", 0f, false),
                        ],
                        Rows: card
                            .AssociatedPartRuns.Select(run =>
                                (IReadOnlyList<string>)
                                    (string[])[
                                        run.WorkOrderDisplay,
                                        run.AssociatedPartNumber,
                                        run.NextDueToRunDate?.ToString("MM/dd/yyyy") ?? string.Empty,
                                        run.WorkOrderStatus,
                                    ]
                            )
                            .ToList()
                    )
                );
            }
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            Helper_Tool_MaterialAvailabilityPartDossier.ReportTitle,
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    /// <summary>Builds the write-in Stock &amp; Supply Transaction Sheet as a block document.</summary>
    /// <param name="cards">The cards loaded for the location range.</param>
    /// <param name="locationRangeLabel">The range label printed in the header.</param>
    /// <param name="receiptStart">The first receipt date the counts cover.</param>
    /// <param name="receiptEnd">The last receipt date the counts cover.</param>
    /// <param name="skidsOrPackages">Skids or packages received per part, when known.</param>
    /// <returns>The document ready for the shared print preview.</returns>
    public static Model_PrintDocument CreateTransactionSheetDocument(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string locationRangeLabel,
        DateTime receiptStart,
        DateTime receiptEnd,
        IReadOnlyDictionary<string, int>? skidsOrPackages = null
    )
    {
        ArgumentNullException.ThrowIfNull(cards);

        var writeInRows = new List<IReadOnlyList<string>>
        {
            (IReadOnlyList<string>)(string[])["", ""],
            (IReadOnlyList<string>)(string[])["", ""],
            (IReadOnlyList<string>)(string[])["", ""],
            (IReadOnlyList<string>)(string[])["", ""],
            (IReadOnlyList<string>)(string[])["", ""],
            (IReadOnlyList<string>)(string[])["", ""],
        };

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: Helper_Tool_MaterialAvailabilityTransactionSheet.SheetTitle,
                Style: Enum_PrintTextStyle.Title
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"Location range: {locationRangeLabel}"
                    + $" · Receipts: {receiptStart:MM/dd/yyyy} - {receiptEnd:MM/dd/yyyy}"
            ),
        };

        foreach (var card in cards)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: $"{card.PartId} — {card.DescriptionDisplay}",
                    Style: Enum_PrintTextStyle.Subtitle
                )
            );

            var skids =
                skidsOrPackages is not null
                && !string.IsNullOrWhiteSpace(card.PartId)
                && skidsOrPackages.TryGetValue(card.PartId, out var skidCount)
                    ? skidCount.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : "—";

            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text:
                        $"Quantity: {card.TotalPositiveQuantityDisplay} · Skids / Pkgs: {skids}"
                )
            );
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Table,
                    Columns:
                    (Model_PrintColumn[])[
                        new("destination", "Destination", 0f, false),
                        new("quantity", "Quantity", 30f, true),
                    ],
                    Rows: writeInRows
                )
            );
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            Helper_Tool_MaterialAvailabilityTransactionSheet.SheetTitle,
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    private static Model_ReportingPreviewModuleSettings? FindModuleSettings(
        IReadOnlyDictionary<string, Model_ReportingPreviewModuleSettings>? moduleSettings,
        string moduleName
    )
    {
        if (moduleSettings is null)
        {
            return null;
        }

        foreach (var pair in moduleSettings)
        {
            if (string.Equals(pair.Key, moduleName, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Value;
            }
        }

        return null;
    }

    private static IReadOnlyList<string> ResolveColumnKeys(
        IReadOnlyList<Model_ReportRow> rows,
        Model_ReportingPreviewModuleSettings? settings
    )
    {
        var availableKeys = rows
            .SelectMany(row => s_reportingColumns.Keys)
            .Distinct(StringComparer.Ordinal)
            .Where(key => rows.Any(row => !string.IsNullOrWhiteSpace(row.GetColumnValue(key))))
            .ToList();

        var savedKeys = settings?.IncludedColumnKeys;
        if (savedKeys is { Count: > 0 })
        {
            var wanted = savedKeys.Where(key => availableKeys.Contains(key, StringComparer.Ordinal))
                .ToList();
            if (wanted.Count > 0)
            {
                return wanted;
            }
        }

        var defaults = s_defaultReportingColumnKeys
            .Where(key => availableKeys.Contains(key, StringComparer.Ordinal))
            .ToList();

        return defaults.Count > 0 ? defaults : availableKeys;
    }

    private static (string Header, float WidthMm, bool AlignRight) ResolveColumn(string key) =>
        s_reportingColumns.TryGetValue(key, out var column)
            ? column
            : (key, 0f, false);

    private static (string Part, string Lot, string Day) CreateGroupKey(
        Model_ReportRow row,
        bool perDay,
        bool includeLot
    )
    {
        var part = NormalizeGroupValue(row.PartNumber, "No Part Number");
        var lot = includeLot ? NormalizeGroupValue(row.HeatLotNumber, "No Lot") : string.Empty;
        var day = perDay ? GetRowDate(row).ToString("yyyy-MM-dd") : string.Empty;

        return (part, lot, day);
    }

    private static DateTime GetRowDate(Model_ReportRow row)
    {
        if (row.TransactionDate.HasValue)
        {
            return row.TransactionDate.Value.Date;
        }

        if (row.CreatedDate != default)
        {
            return row.CreatedDate.Date;
        }

        return row.CreatedAt?.Date ?? DateTime.MinValue;
    }

    private static string NormalizeGroupValue(string? value, string emptyLabel)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? emptyLabel : trimmed;
    }

    private static Model_ReportRow MergeGroup(IReadOnlyList<Model_ReportRow> group)
    {
        var first = group[0];

        return new Model_ReportRow
        {
            Id = string.Empty,
            PONumber = CommonText(group.Select(row => row.PONumber), "Multiple POs"),
            POLineNumber = CommonText(
                group.Select(row => row.POLineNumber),
                "Multiple PO Lines"
            ),
            PartNumber = CommonText(
                group.Select(row => row.PartNumber),
                "Multiple Part Numbers"
            ),
            PartDescription = CommonText(
                group.Select(row => row.PartDescription),
                "Multiple Part Descriptions"
            ),
            ImagePath = first.ImagePath,
            Quantity = group.Any(row => row.Quantity.HasValue)
                ? group.Sum(row => row.Quantity ?? 0m)
                : null,
            WeightLbs = group.Any(row => row.WeightLbs.HasValue)
                ? group.Sum(row => row.WeightLbs ?? 0m)
                : null,
            HeatLotNumber = CommonText(group.Select(row => row.HeatLotNumber), "Multiple Lots"),
            CreatedDate = group.Min(row => row.CreatedDate),
            TransactionDate = CommonNullableDate(group.Select(row => row.TransactionDate)),
            CreatedAt = CommonNullableDate(group.Select(row => row.CreatedAt)),
            SourceModule = CommonText(group.Select(row => row.SourceModule), string.Empty),
            EmployeeNumber = CommonText(
                group.Select(row => row.EmployeeNumber),
                "Multiple Employees"
            ),
            CreatedByUsername = CommonText(
                group.Select(row => row.CreatedByUsername),
                "Multiple Users"
            ),
            UserId = CommonText(group.Select(row => row.UserId), "Multiple Users"),
            DunnageType = CommonText(
                group.Select(row => row.DunnageType),
                "Multiple Non-Inventoried Types"
            ),
            SpecsCombined = CommonText(group.Select(row => row.SpecsCombined), "Multiple Specs"),
            ShipmentNumber = CommonInt(group.Select(row => row.ShipmentNumber)),
            ReceiverNumber = CommonText(
                group.Select(row => row.ReceiverNumber),
                "Multiple Receivers"
            ),
            Status = CommonText(group.Select(row => row.Status), "Multiple Statuses"),
            PartCount = group.Any(row => row.PartCount.HasValue)
                ? group.Sum(row => row.PartCount ?? 0)
                : null,
            Location = CommonText(group.Select(row => row.Location), "Multiple Locations"),
            VendorName = CommonText(group.Select(row => row.VendorName), string.Empty),
            Notes = CommonText(group.Select(row => row.Notes), string.Empty),
            LoadNumber = CommonInt(group.Select(row => row.LoadNumber)),
            LabelNumber = CommonInt(group.Select(row => row.LabelNumber)),
            PackagesPerLoad = CommonInt(group.Select(row => row.PackagesPerLoad)),
            PackageTypeName = CommonText(group.Select(row => row.PackageTypeName), string.Empty),
            WeightPerPackage = CommonDecimal(group.Select(row => row.WeightPerPackage)),
            PoStatus = CommonText(group.Select(row => row.PoStatus), "Multiple Statuses"),
            PoDueDate = CommonNullableDate(group.Select(row => row.PoDueDate)),
            QtyOrdered = group.Any(row => row.QtyOrdered.HasValue)
                ? group.Sum(row => row.QtyOrdered ?? 0m)
                : null,
            UnitOfMeasure = CommonText(group.Select(row => row.UnitOfMeasure), string.Empty),
            RemainingQuantity = group.Any(row => row.RemainingQuantity.HasValue)
                ? group.Sum(row => row.RemainingQuantity ?? 0)
                : null,
            IsNonPOItem = group.All(row => row.IsNonPOItem),
            IsQualityHoldRequired = group.All(row => row.IsQualityHoldRequired),
            IsQualityHoldAcknowledged = group.All(row => row.IsQualityHoldAcknowledged),
            QualityHoldRestrictionType = CommonText(
                group.Select(row => row.QualityHoldRestrictionType),
                string.Empty
            ),
            PartSkidTotal = group.Any(row => row.PartSkidTotal.HasValue)
                ? group.Sum(row => row.PartSkidTotal ?? 0)
                : null,
            CoilsOnSkid = CommonInt(group.Select(row => row.CoilsOnSkid)),
            QuantityPerSkid = CommonInt(group.Select(row => row.QuantityPerSkid)),
            ReceivedSkidCount = group.Any(row => row.ReceivedSkidCount.HasValue)
                ? group.Sum(row => row.ReceivedSkidCount ?? 0)
                : null,
        };
    }

    private static string CommonText(IEnumerable<string?> values, string mixedPlaceholder)
    {
        var distinct = values
            .Select(value => value?.Trim() ?? string.Empty)
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (distinct.Count == 0)
        {
            return string.Empty;
        }

        return distinct.Count == 1 ? distinct[0] : mixedPlaceholder;
    }

    private static DateTime? CommonNullableDate(IEnumerable<DateTime?> values)
    {
        var distinct = values.Where(value => value.HasValue).Select(value => value!.Value).Distinct().ToList();

        return distinct.Count == 1 ? distinct[0] : null;
    }

    private static int? CommonInt(IEnumerable<int?> values)
    {
        var distinct = values.Where(value => value.HasValue).Select(value => value!.Value).Distinct().ToList();

        return distinct.Count == 1 ? distinct[0] : null;
    }

    private static decimal? CommonDecimal(IEnumerable<decimal?> values)
    {
        var distinct = values
            .Where(value => value.HasValue)
            .Select(value => value!.Value)
            .Distinct()
            .ToList();

        return distinct.Count == 1 ? distinct[0] : null;
    }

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
    }

    private static byte[]? RenderAnalyticsChart(
        IReadOnlyList<Model_Tool_ReceivingAnalyticsPoint> points,
        string period,
        bool scopeParts,
        bool scopeCoils,
        bool scopeFlat,
        bool scopeOutside,
        bool scopeUninventoried
    )
    {
        try
        {
            var categories = new[]
            {
                (Key: Translation_ReceivingAnalyticsCategory.ErpParts, Label: "Parts", Color: SKColors.DodgerBlue, Enabled: scopeParts),
                (Key: Translation_ReceivingAnalyticsCategory.ErpMmcCoils, Label: "MMC (Coils)", Color: SKColors.MediumSeaGreen, Enabled: scopeCoils),
                (Key: Translation_ReceivingAnalyticsCategory.ErpMmfFlat, Label: "MMF (Flat)", Color: SKColors.MediumPurple, Enabled: scopeFlat),
                (Key: Translation_ReceivingAnalyticsCategory.ErpOutsideService, Label: "Outside Service", Color: SKColors.Orange, Enabled: scopeOutside),
                (Key: Translation_ReceivingAnalyticsCategory.ErpUninventoried, Label: "Uninventoried", Color: SKColors.Gray, Enabled: scopeUninventoried),
            };

            var buckets = points.Select(point => ResolveBucketStart(point.Date, period))
                .Distinct()
                .OrderBy(bucket => bucket)
                .ToList();
            var bucketIndex = buckets
                .Select((bucket, index) => (bucket, index))
                .ToDictionary(pair => pair.bucket, pair => pair.index);

            var series = new List<ISeries>();
            foreach (var category in categories)
            {
                if (!category.Enabled)
                {
                    continue;
                }

                var values = new List<AnalyticsChartPoint>();
                for (var bucket = 0; bucket < buckets.Count; bucket++)
                {
                    var count = points
                        .Where(point =>
                            string.Equals(point.Category, category.Key, StringComparison.Ordinal)
                            && ResolveBucketStart(point.Date, period) == buckets[bucket]
                        )
                        .Sum(point => point.LineCount);

                    if (count > 0)
                    {
                        values.Add(new AnalyticsChartPoint(bucket, count));
                    }
                }

                if (values.Count == 0)
                {
                    continue;
                }

                series.Add(
                    new LineSeries<AnalyticsChartPoint>
                    {
                        Name = category.Label,
                        Values = values,
                        Mapping = (point, _) => new(point.X, point.Count),
                        GeometrySize = 6,
                        Stroke = new SolidColorPaint(category.Color) { StrokeThickness = 2 },
                        Fill = null,
                    }
                );
            }

            if (series.Count == 0)
            {
                return null;
            }

            var labels = buckets
                .Select(bucket => FormatBucketLabel(bucket, period))
                .ToList();

            var chart = new SKCartesianChart
            {
                Width = 900,
                Height = 500,
                Series = series.ToArray(),
                XAxes = (ICartesianAxis[])
                    [
                        new Axis
                        {
                            Labels = labels,
                            LabelsRotation = string.Equals(period, "Day", StringComparison.OrdinalIgnoreCase) ? 0 : -45,
                            TextSize = 12,
                            MinStep = 1,
                            UnitWidth = 1,
                        },
                    ],
                YAxes = (ICartesianAxis[])
                    [
                        new Axis
                        {
                            Labeler = value => ((int)value).ToString(),
                            TextSize = 12,
                        },
                    ],
            };

            using var image = chart.GetImage();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static DateTime ResolveBucketStart(DateTime date, string period)
    {
        var day = date.Date;

        return period switch
        {
            "Week" => day.AddDays(-(int)day.DayOfWeek),
            "Month" => new DateTime(day.Year, day.Month, 1),
            _ => day,
        };
    }

    private static string FormatBucketLabel(DateTime bucketStart, string period) =>
        period switch
        {
            "Week" => $"Week of {bucketStart:MM/dd}",
            "Month" => bucketStart.ToString("MMM yyyy"),
            _ => bucketStart.ToShortDateString(),
        };

    private sealed record AnalyticsChartPoint(int X, int Count);
}
