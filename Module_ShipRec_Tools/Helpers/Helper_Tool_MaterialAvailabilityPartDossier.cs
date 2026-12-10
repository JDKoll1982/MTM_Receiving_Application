using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;

/// <summary>
/// The Stock &amp; Supply Report, known on the floor as the part dossier: what one search found, then one
/// card per part answering four questions in order — where the stock position stands, which bins hold it,
/// what is inbound, and which runs will pull it.
/// </summary>
/// <remarks>
/// The report travels without the application, so the search, the scope and the filter are printed with it
/// and the net position is spelled out as <c>NET (OH + IN − RUNS)</c> rather than left to be inferred. The
/// document is built from the block model: the words, the columns, the sort orders and the totals follow the
/// design, while fills, rails and side-by-side tables belong to the renderer and are not expressible here.
/// </remarks>
public static class Helper_Tool_MaterialAvailabilityPartDossier
{
    /// <summary>The report's own name, printed at the top of every page.</summary>
    public const string ReportTitle = "Stock & Supply Report";

    /// <summary>What the foot of the report says, so a detached page still names its tool.</summary>
    public const string PageFooterText = "ShipRec Tools · Stock & Supply";

    private const decimal Nothing = 0m;

    /// <summary>
    /// How many row units one page holds once its title band and footer have taken their share. A data row
    /// costs one unit, a section caption and its column header cost three between them.
    /// </summary>
    private const int PageUnits = 38;

    /// <summary>What a caption, a column header and a total row cost a page, all together.</summary>
    private const int TableChromeUnits = 3;

    /// <summary>
    /// Builds the dossier as one document whose pages break where the design says, so the browser pages it
    /// and the application does not have to.
    /// </summary>
    /// <param name="cards">The parts on the board, in the order the search returned them.</param>
    /// <param name="searchLabel">What the search was by.</param>
    /// <param name="searchTerm">The term that was searched.</param>
    /// <param name="warehouseCode">The warehouse the results came from.</param>
    /// <param name="lookAheadOption">The look-ahead the board was showing, in days.</param>
    /// <param name="printedAt">The moment the snapshot was taken; the current time when not given.</param>
    /// <returns>The whole document, ready for a browser.</returns>
    /// <exception cref="ArgumentNullException">The card list is missing.</exception>
    public static string BuildDocument(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string searchLabel,
        string searchTerm,
        string warehouseCode,
        string lookAheadOption,
        DateTimeOffset? printedAt = null
    ) =>
        DocumentHead
        + string.Concat(
            BuildSections(
                cards,
                searchLabel,
                searchTerm,
                warehouseCode,
                lookAheadOption,
                printedAt
            )
        )
        + DocumentFoot;

    private static string DocumentHead =>
        "<!doctype html><html><head><meta charset=\"utf-8\"><title>"
        + ReportTitle
        + "</title><style>"
        + DossierCss
        + "</style></head><body>";

    private const string DocumentFoot = "</body></html>";

    private static IReadOnlyList<string> BuildSections(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string searchLabel,
        string searchTerm,
        string warehouseCode,
        string lookAheadOption,
        DateTimeOffset? printedAt = null
    )
    {
        ArgumentNullException.ThrowIfNull(cards);

        var stamp = printedAt ?? DateTimeOffset.Now;
        var scope =
            $"Search: {Value(searchTerm, "current results")}"
            + $" | Scope: {Value(warehouseCode, "all warehouses")}"
            + $" | Filter: look ahead {Value(lookAheadOption, "30")} days";
        var provenance =
            $"Printed {stamp:yyyy-MM-dd HH:mm}"
            + $" · {cards.Count} part{(cards.Count == 1 ? string.Empty : "s")}"
            + (
                string.IsNullOrWhiteSpace(searchLabel)
                    ? string.Empty
                    : $" · by {searchLabel.Trim()}"
            );

        var pages = new List<StringBuilder>();
        var used = 0;
        var partBand = string.Empty;

        void NewPage()
        {
            var page = new StringBuilder();

            page.Append("<section class=\"page\">");
            page.Append("<h1>").Append(ReportTitle).Append("</h1>");
            page.Append("<p class=\"scope\">").Append(Escape(scope)).Append("</p>");
            page.Append("<p class=\"stamp\">").Append(Escape(provenance)).Append("</p>");
            page.Append("<div class=\"rule\"></div><div class=\"body\">");

            pages.Add(page);
            used = 4;
        }

        void Want(int units)
        {
            if (PageUnits - used < units)
            {
                NewPage();
            }
        }

        void Emit(string html, int units)
        {
            pages[^1].Append(html);
            used += units;
        }

        void ReopenPartBand(int before)
        {
            if (pages.Count != before && partBand.Length > 0)
            {
                Emit(partBand, 2);
            }
        }

        void PlaceTable(
            string caption,
            IReadOnlyList<string> headers,
            IReadOnlyList<string[]> rows,
            string totalLabel,
            string totalValue,
            IReadOnlyList<bool> numeric,
            string emptyText
        )
        {
            Want(2);

            if (rows.Count == 0)
            {
                Emit(
                    "<div class=\"tbl\"><p class=\"cap\">"
                        + Escape(caption)
                        + "</p><p class=\"empty\">"
                        + Escape(emptyText)
                        + "</p></div>",
                    2
                );
                return;
            }

            var start = 0;
            var continuation = false;

            while (start < rows.Count)
            {
                var before = pages.Count;
                Want(TableChromeUnits + 1);
                ReopenPartBand(before);

                var take = Math.Min(rows.Count - start, PageUnits - used - TableChromeUnits);
                var slice = new List<string[]>(take);

                for (var index = 0; index < take; index++)
                {
                    slice.Add(rows[start + index]);
                }

                start += take;
                var last = start >= rows.Count;

                Emit(
                    RenderTable(
                        caption,
                        continuation,
                        headers,
                        slice,
                        last ? totalLabel : null,
                        last ? totalValue : null,
                        numeric
                    ),
                    take + TableChromeUnits
                );
                continuation = true;

                if (!last)
                {
                    NewPage();
                    ReopenPartBand(before);
                }
            }
        }

        NewPage();

        if (cards.Count == 0)
        {
            Emit("<p class=\"empty\">No parts matched this search.</p>", 3);
        }

        foreach (var card in cards)
        {
            if (pages.Count > 0 && used > 4)
            {
                // One part per page: a planner hands the sheet for one part to the floor for that part.
                NewPage();
            }

            partBand = RenderPartHeader(card, "continued");
            Emit(RenderPartHeader(card), 3);
            Emit(RenderRollup(card), 2);

            PlaceTable(
                "Locations on hand",
                ["Location", "Qty"],
                card
                    .CurrentLocations.OrderBy(
                        location => location.LocationId,
                        StringComparer.OrdinalIgnoreCase
                    )
                    .Select(location =>
                        new[] { Value(location.LocationId, "—"), Number(location.Quantity) }
                    )
                    .ToList(),
                "Total on hand",
                Number(card.TotalPositiveQuantity),
                [false, true],
                "No on-hand locations."
            );

            PlaceTable(
                "Inbound supply",
                ["Due", "Document", "Vendor", "Open"],
                card
                    .IncomingLines.OrderBy(line => line.Date ?? DateTime.MaxValue)
                    .ThenBy(line => line.PONumber, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(line => line.POLineNumber, StringComparer.OrdinalIgnoreCase)
                    .Select(line =>
                        new[]
                        {
                            Due(line),
                            Document(line),
                            string.IsNullOrWhiteSpace(line.VendorName) ? "—" : line.VendorName.Trim(),
                            Number(line.RemainingQty),
                        }
                    )
                    .ToList(),
                "Total inbound",
                Number(card.IncomingRollup.RemainingQty),
                [false, false, false, true],
                "No open inbound supply."
            );

            PlaceTable(
                "Associated runs",
                ["Run / WO", "Parent part", "Status", "Need date", "Balance"],
                card
                    .AssociatedPartRuns.OrderBy(run => run.NextDueToRunDate ?? DateTime.MaxValue)
                    .ThenBy(run => run.WorkOrderDisplay, StringComparer.OrdinalIgnoreCase)
                    .Select(run =>
                        new[]
                        {
                            Value(run.WorkOrderDisplay, "—"),
                            Value(run.AssociatedPartNumber, "—"),
                            Value(run.WorkOrderStatusDisplay, "—"),
                            ShortDate(run.NextDueToRunDate),
                            Number(run.RequiredPartsQuantity),
                        }
                    )
                    .ToList(),
                "Total run demand",
                Number(card.AssociatedPartRuns.Sum(run => run.RequiredPartsQuantity)),
                [false, false, false, false, true],
                "No associated runs."
            );
        }

        var sections = new List<string>(pages.Count);

        for (var index = 0; index < pages.Count; index++)
        {
            pages[index]
                .Append("</div><footer><span>")
                .Append(PageFooterText)
                .Append("</span><span>Page ")
                .Append(index + 1)
                .Append(" of ")
                .Append(pages.Count)
                .Append("</span></footer></section>");
            sections.Add(pages[index].ToString());
        }

        return sections;
    }

    /// <summary>
    private static string RenderPartHeader(
        Model_Tool_MaterialAvailabilityCard card,
        string? note = null
    ) =>
        "<div class=\"part\"><span class=\"partid\">"
        + Escape(Value(card.PartId, "—"))
        + "</span><span class=\"partdesc\">"
        + Escape(Description(card))
        + "</span><span class=\"partmeta\">"
        + Escape(
            note
                ?? card.CurrentLocations.Count
                    + " location"
                    + Plural(card.CurrentLocations.Count)
        )
        + "</span></div>";

    private static string RenderRollup(Model_Tool_MaterialAvailabilityCard card)
    {
        var runs = card.AssociatedPartRuns.Sum(run => run.RequiredPartsQuantity);
        var net = card.TotalPositiveQuantity + card.IncomingRollup.RemainingQty - runs;

        return "<div class=\"rollup\">"
            + Measure("ON HAND", Number(card.TotalPositiveQuantity))
            + Measure("INBOUND", Number(card.IncomingRollup.RemainingQty))
            + Measure("RUNS", Number(runs))
            + "<div class=\"cell net\"><span class=\"mlabel\">NET (OH + IN − RUNS)</span>"
            + "<span class=\"mvalue\">"
            + Escape(Signed(net))
            + "</span></div></div>";
    }

    private static string Measure(string label, string value) =>
        "<div class=\"cell\"><span class=\"mlabel\">"
        + Escape(label)
        + "</span><span class=\"mvalue\">"
        + Escape(value)
        + "</span></div>";

    private static string RenderTable(
        string caption,
        bool continuation,
        IReadOnlyList<string> headers,
        IReadOnlyList<string[]> rows,
        string? totalLabel,
        string? totalValue,
        IReadOnlyList<bool> numeric
    )
    {
        var html = new StringBuilder();

        html.Append("<div class=\"tbl\"><p class=\"cap\">").Append(Escape(caption.ToUpperInvariant()));

        if (continuation)
        {
            html.Append(" <span class=\"cont\">(cont.)</span>");
        }

        html.Append("</p><table><thead><tr>");

        for (var index = 0; index < headers.Count; index++)
        {
            html.Append("<th").Append(numeric[index] ? " class=\"num\"" : string.Empty).Append('>')
                .Append(Escape(headers[index])).Append("</th>");
        }

        html.Append("</tr></thead><tbody>");

        foreach (var row in rows)
        {
            html.Append("<tr>");

            for (var index = 0; index < row.Length; index++)
            {
                html.Append("<td").Append(numeric[index] ? " class=\"num\"" : string.Empty).Append('>')
                    .Append(Escape(row[index])).Append("</td>");
            }

            html.Append("</tr>");
        }

        html.Append("</tbody>");

        if (!string.IsNullOrEmpty(totalLabel))
        {
            html.Append("<tfoot><tr><td class=\"tot\" colspan=\"")
                .Append(Math.Max(1, headers.Count - 1))
                .Append("\">")
                .Append(Escape(totalLabel))
                .Append("</td><td class=\"num tot\">")
                .Append(Escape(totalValue ?? string.Empty))
                .Append("</td></tr></tfoot>");
        }

        html.Append("</table></div>");

        return html.ToString();
    }

    private static string Escape(string value) => System.Net.WebUtility.HtmlEncode(value);

    private const string DossierCss =
        "@page{size:8.5in 11in;margin:0}"
        + "html,body{margin:0;padding:0;background:#fff;font-family:'Segoe UI',sans-serif;"
        + "color:#102027;-webkit-print-color-adjust:exact;print-color-adjust:exact}"
        + ".page{width:8.5in;height:11in;box-sizing:border-box;padding:0.30in;display:flex;"
        + "flex-direction:column;overflow:hidden;page-break-after:always;break-after:page}"
        + ".page:last-child{page-break-after:auto;break-after:auto}"
        + "h1{margin:0;flex:0 0 auto;text-align:center;font-size:15.5pt;font-weight:700;"
        + "letter-spacing:-0.01em}"
        + ".scope{margin:2pt 0 0;flex:0 0 auto;text-align:center;font-size:8.6pt;color:#3C4F5C}"
        + ".stamp{margin:1pt 0 0;flex:0 0 auto;text-align:center;font-size:7.8pt;color:#6C7F8E}"
        + ".rule{margin:8pt 0 8pt;flex:0 0 auto;border-bottom:2pt solid #0B6157}"
        + ".body{flex:1 1 auto;min-height:0;overflow:hidden}"
        + ".part{display:flex;align-items:baseline;gap:9pt;padding:5.5pt 9pt;"
        + "border:1.25pt solid #263642;border-left:3.5pt solid #0B6157;border-radius:4pt;background:#F2F6F6}"
        + ".partid{font-family:Consolas,'Cascadia Mono',monospace;font-size:11pt;font-weight:700;color:#0B4F47}"
        + ".partdesc{flex:1 1 auto;font-size:9.4pt;font-weight:600;color:#1C2A35;white-space:nowrap;"
        + "overflow:hidden;text-overflow:ellipsis}"
        + ".partmeta{font-size:7.6pt;color:#4F6470;text-transform:uppercase;letter-spacing:0.05em}"
        + ".rollup{display:grid;grid-template-columns:repeat(3,1fr) 1.25fr;gap:1pt;margin:6pt 0 2pt;"
        + "background:#CBD5DD;border:1pt solid #CBD5DD;border-radius:3pt;overflow:hidden}"
        + ".cell{background:#fff;padding:4pt 9pt;display:flex;flex-direction:column;gap:1pt}"
        + ".cell.net{background:#F2F6F6}"
        + ".mlabel{font-size:6.4pt;font-weight:700;text-transform:uppercase;letter-spacing:0.06em;color:#4F6470}"
        + ".mvalue{font-size:12pt;font-weight:700;font-variant-numeric:tabular-nums;color:#102027}"
        + ".cell.net .mvalue{color:#0B4F47}"
        + ".tbl{margin-top:6pt}"
        + ".cap{margin:0 0 2pt;font-size:7.4pt;font-weight:700;text-transform:uppercase;"
        + "letter-spacing:0.07em;color:#0B4F47}"
        + ".cont{font-weight:600;color:#6C7F8E;letter-spacing:0}"
        + "table{width:100%;border-collapse:collapse}"
        + "thead th{font-size:7pt;font-weight:700;text-transform:uppercase;letter-spacing:0.05em;"
        + "color:#3C4F5C;background:#F9FBFB;padding:2.5pt 8pt;text-align:left;border-bottom:1pt solid #96A7B4}"
        + "tbody td{font-size:8.6pt;padding:2.5pt 8pt;border-bottom:1pt solid #DCE5EC;height:15pt}"
        + "tbody tr:nth-child(even) td{background:#FCFDFE}"
        + "th.num,td.num{text-align:right;font-variant-numeric:tabular-nums}"
        + "tfoot td{border-top:1.15pt solid #6C7F8E;border-bottom:none;background:#F6F9F9;"
        + "font-weight:700;font-size:8.2pt}"
        + "td.tot{text-transform:uppercase;letter-spacing:0.05em;color:#354754}"
        + ".empty{margin:2pt 0 0;font-size:8.4pt;color:#6C7F8E;font-style:italic}"
        + "footer{flex:0 0 auto;margin-top:8pt;display:flex;justify-content:space-between;"
        + "font-size:8pt;color:#526473;border-top:1pt solid #D5DFE7;padding-top:4pt}";

    /// <summary>
    /// Builds the dossier for the parts the board is showing.
    /// </summary>
    /// <param name="cards">The parts on the board, in the order the search returned them.</param>
    /// <param name="searchLabel">What the search was by, for example <c>Location</c>.</param>
    /// <param name="searchTerm">The term that was searched.</param>
    /// <param name="warehouseCode">The warehouse the results came from.</param>
    /// <param name="lookAheadOption">The look-ahead the board was showing, in days.</param>
    /// <param name="printedAt">The moment the snapshot was taken; the current time when not given.</param>
    /// <returns>The document, ready for the preview.</returns>
    /// <exception cref="ArgumentNullException">The card list is missing.</exception>
    public static Model_PrintDocument Create(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string searchLabel,
        string searchTerm,
        string warehouseCode,
        string lookAheadOption,
        DateTimeOffset? printedAt = null
    )
    {
        ArgumentNullException.ThrowIfNull(cards);

        var stamp = printedAt ?? DateTimeOffset.Now;
        var blocks = new List<Model_PrintBlock>
        {
            new(Enum_PrintBlockKind.Text, Text: ReportTitle, Style: Enum_PrintTextStyle.Title),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"Search: {Value(searchTerm, "current results")}"
                    + $" | Scope: {Value(warehouseCode, "all warehouses")}"
                    + $" | Filter: look ahead {Value(lookAheadOption, "30")} days",
                Style: Enum_PrintTextStyle.Subtitle
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"Printed {stamp:yyyy-MM-dd HH:mm}"
                    + $" · {cards.Count} part{(cards.Count == 1 ? string.Empty : "s")}"
                    + (string.IsNullOrWhiteSpace(searchLabel) ? string.Empty : $" · by {searchLabel.Trim()}")
            ),
        };

        if (cards.Count == 0)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: "No parts matched this search."
                )
            );
        }

        foreach (var card in cards)
        {
            AddPart(blocks, card);
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            ReportTitle,
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    private static void AddPart(List<Model_PrintBlock> blocks, Model_Tool_MaterialAvailabilityCard card)
    {
        var onHand = card.TotalPositiveQuantity;
        var inbound = card.IncomingRollup.RemainingQty;
        var runs = card.AssociatedPartRuns.Sum(run => run.RequiredPartsQuantity);
        var net = onHand + inbound - runs;

        blocks.Add(
            new Model_PrintBlock(
                Enum_PrintBlockKind.Text,
                Text: $"{card.PartId} — {Description(card)}",
                Style: Enum_PrintTextStyle.Subtitle
            )
        );

        blocks.Add(
            new Model_PrintBlock(
                Enum_PrintBlockKind.Text,
                Text: $"{card.CurrentLocations.Count} location{Plural(card.CurrentLocations.Count)}"
            )
        );

        blocks.Add(
            new Model_PrintBlock(
                Enum_PrintBlockKind.Table,
                Columns:
                [
                    new Model_PrintColumn("measure", "Measure", 0f, false),
                    new Model_PrintColumn("value", "Quantity", 45f, true),
                ],
                Rows:
                [
                    (IReadOnlyList<string>)["ON HAND", Number(onHand)],
                    ["INBOUND", Number(inbound)],
                    ["ASSOCIATED RUNS", Number(runs)],
                    ["NET (OH + IN − RUNS)", Signed(net)],
                ],
                Footer: PageFooterText
            )
        );

        AddLocations(blocks, card);
        AddInbound(blocks, card);
        AddRuns(blocks, card);
    }

    private static void AddLocations(List<Model_PrintBlock> blocks, Model_Tool_MaterialAvailabilityCard card)
    {
        blocks.Add(Heading("Locations on hand"));

        if (card.CurrentLocations.Count == 0)
        {
            blocks.Add(Empty("No on-hand locations."));
            return;
        }

        var locations = card.CurrentLocations
            .OrderBy(location => location.LocationId, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rows = locations
            .Select(location => (IReadOnlyList<string>)[location.LocationId, Number(location.Quantity)])
            .ToList();

        rows.Add(["Total on hand", Number(card.TotalPositiveQuantity)]);

        blocks.Add(
            new Model_PrintBlock(
                Enum_PrintBlockKind.Table,
                Columns:
                [
                    new Model_PrintColumn("location", "Location", 0f, false),
                    new Model_PrintColumn("qty", "Qty", 40f, true),
                ],
                Rows: rows
            )
        );
    }

    private static void AddInbound(List<Model_PrintBlock> blocks, Model_Tool_MaterialAvailabilityCard card)
    {
        blocks.Add(Heading("Inbound supply"));

        if (card.IncomingLines.Count == 0)
        {
            blocks.Add(Empty("No open inbound supply."));
            return;
        }

        var lines = card.IncomingLines
            .OrderBy(line => line.Date ?? DateTime.MaxValue)
            .ThenBy(line => line.PONumber, StringComparer.OrdinalIgnoreCase)
            .ThenBy(line => line.POLineNumber, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rows = lines
            .Select(line => (IReadOnlyList<string>)
                [
                    Due(line),
                    Document(line),
                    string.IsNullOrWhiteSpace(line.VendorName) ? "—" : line.VendorName.Trim(),
                    Number(line.RemainingQty),
                ]
            )
            .ToList();

        rows.Add(
            [
                "Total inbound",
                string.Empty,
                string.Empty,
                Number(card.IncomingRollup.RemainingQty),
            ]
        );

        blocks.Add(
            new Model_PrintBlock(
                Enum_PrintBlockKind.Table,
                Columns:
                [
                    new Model_PrintColumn("due", "Due", 20f, false),
                    new Model_PrintColumn("document", "Document", 42f, false),
                    new Model_PrintColumn("vendor", "Vendor", 0f, false),
                    new Model_PrintColumn("open", "Open", 30f, true),
                ],
                Rows: rows
            )
        );
    }

    private static void AddRuns(List<Model_PrintBlock> blocks, Model_Tool_MaterialAvailabilityCard card)
    {
        blocks.Add(Heading("Associated runs"));

        if (card.AssociatedPartRuns.Count == 0)
        {
            blocks.Add(Empty("No associated runs."));
            return;
        }

        var runs = card.AssociatedPartRuns
            .OrderBy(run => run.NextDueToRunDate ?? DateTime.MaxValue)
            .ThenBy(run => run.WorkOrderDisplay, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rows = runs
            .Select(run => (IReadOnlyList<string>)
                [
                    Value(run.WorkOrderDisplay, "—"),
                    Value(run.AssociatedPartNumber, "—"),
                    Value(run.WorkOrderStatusDisplay, "—"),
                    ShortDate(run.NextDueToRunDate),
                    Number(run.RequiredPartsQuantity),
                ]
            )
            .ToList();

        rows.Add(
            [
                "Total run demand",
                string.Empty,
                string.Empty,
                string.Empty,
                Number(runs.Sum(run => run.RequiredPartsQuantity)),
            ]
        );

        blocks.Add(
            new Model_PrintBlock(
                Enum_PrintBlockKind.Table,
                Columns:
                [
                    new Model_PrintColumn("run", "Run / WO", 30f, false),
                    new Model_PrintColumn("parent", "Parent part", 32f, false),
                    new Model_PrintColumn("status", "Status", 28f, false),
                    new Model_PrintColumn("need", "Need date", 24f, false),
                    new Model_PrintColumn("balance", "Balance", 0f, true),
                ],
                Rows: rows
            )
        );
    }

    private static Model_PrintBlock Heading(string title) =>
        new(Enum_PrintBlockKind.Text, Text: title.ToUpperInvariant(), Style: Enum_PrintTextStyle.Body);

    private static Model_PrintBlock Empty(string text) =>
        new(Enum_PrintBlockKind.Text, Text: text);

    private static string Description(Model_Tool_MaterialAvailabilityCard card) =>
        string.IsNullOrWhiteSpace(card.PartDescription) ? "—" : card.PartDescription.Trim();

    private static string Due(Model_Tool_MaterialAvailabilityIncomingLine line) =>
        line.Date is { } date ? ShortDate(date) : Value(line.DateLabel, "—");

    private static string Document(Model_Tool_MaterialAvailabilityIncomingLine line)
    {
        var po = Value(line.PONumber, "—");

        return string.IsNullOrWhiteSpace(line.POLineNumber)
            ? po
            : $"{po} / {line.POLineNumber.Trim()}";
    }

    private static string ShortDate(DateTime? date) =>
        date is { } value ? value.ToString("MM-dd", CultureInfo.InvariantCulture) : "—";

    private static string Number(decimal value) =>
        value == Nothing
            ? "0"
            : value.ToString("#,##0.##", CultureInfo.InvariantCulture);

    /// <summary>
    /// A net position always carries its sign, so a planner never has to decide whether a bare number means
    /// covered or short. A true minus sign is used, because a hyphen reads as a dash.
    /// </summary>
    private static string Signed(decimal value) =>
        value switch
        {
            > 0m => "+" + value.ToString("#,##0.##", CultureInfo.InvariantCulture),
            < 0m => "−" + Math.Abs(value).ToString("#,##0.##", CultureInfo.InvariantCulture),
            _ => "0",
        };

    private static string Plural(int count) => count == 1 ? string.Empty : "s";

    private static string Value(string? text, string fallback) =>
        string.IsNullOrWhiteSpace(text) ? fallback : text.Trim();
}
