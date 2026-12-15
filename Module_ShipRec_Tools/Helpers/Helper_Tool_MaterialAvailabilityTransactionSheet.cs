using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;

/// <summary>
/// The Material Availability Transaction Sheet: a write-in putaway form an operator carries while moving
/// stock out of a receiving staging location. Each part gets one card that identifies the receipt and
/// leaves six destination lines to write on, because almost every skid goes to one location and only
/// rarely does a receipt split.
/// </summary>
/// <remarks>
/// The page is portrait with cards arranged in two columns and four rows, so eight parts print on one
/// page. Each card's table is two columns — where it went, then how much — so a destination bin has the
/// full half-page width for handwriting.
/// </remarks>
public static class Helper_Tool_MaterialAvailabilityTransactionSheet
{
    /// <summary>The sheet's own name, printed at the top of every page.</summary>
    public const string SheetTitle = "Material Availability Transaction Sheet";

    /// <summary>What the foot of the sheet says, so a detached page still names its tool.</summary>
    public const string PageFooterText = "ShipRec Tools · Stock & Supply";

    /// <summary>How many destination lines one card leaves for handwriting.</summary>
    private const int WriteInRows = 6;

    private static string Description(Model_Tool_MaterialAvailabilityCard card) =>
        string.IsNullOrWhiteSpace(card.PartDescription)
            ? "—"
            : card.PartDescription.Trim();

    private static string Skids(IReadOnlyDictionary<string, int>? counts, string partId) =>
        counts is not null
        && !string.IsNullOrWhiteSpace(partId)
        && counts.TryGetValue(partId, out var count)
            ? count.ToString(CultureInfo.InvariantCulture)
            : "—";

    private static string Number(decimal value) =>
        value.ToString("#,##0.##", CultureInfo.InvariantCulture);

    /// <summary>Cards are laid out two across and four down on each page.</summary>
    private const int CardsPerRow = 2;

    private const int RowsPerPage = 4;

    /// <summary>How many cards the design fits on one page.</summary>
    private const int CardsPerPage = CardsPerRow * RowsPerPage;

    /// <summary>
    /// Builds the sheet as one document whose pages break where the cards end, so the browser prints it
    /// without the application having to page it.
    /// </summary>
    /// <param name="cards">The parts on the board, one card each.</param>
    /// <param name="warehouseLocation">The staging location the sheet is for.</param>
    /// <param name="skidsOrPackages">How many skids or packages each part received, when the count is known.</param>
    /// <param name="receiptDateRange">The receipt dates the counts cover.</param>
    /// <returns>The whole document, ready for a browser.</returns>
    public static string BuildDocument(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string warehouseLocation,
        IReadOnlyDictionary<string, int>? skidsOrPackages,
        string receiptDateRange
    ) =>
        DocumentHead
        + string.Concat(
            BuildSections(cards, warehouseLocation, skidsOrPackages, receiptDateRange)
        )
        + DocumentFoot;

    private static IReadOnlyList<string> BuildSections(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string warehouseLocation,
        IReadOnlyDictionary<string, int>? skidsOrPackages,
        string receiptDateRange
    )
    {
        ArgumentNullException.ThrowIfNull(cards);

        var ordered = cards.OrderBy(item => item.PartId, StringComparer.OrdinalIgnoreCase).ToList();
        var pageCount = Math.Max(1, (int)Math.Ceiling(ordered.Count / (double)CardsPerPage));
        var sections = new List<string>(pageCount);

        for (var page = 0; page < pageCount; page++)
        {
            var shown = ordered.Skip(page * CardsPerPage).Take(CardsPerPage).ToList();
            var html = new StringBuilder();

            html.Append("<section class=\"page\">");
            html.Append("<h1>").Append(SheetTitle).Append("</h1>");
            html.Append("<p class=\"scope\">Warehouse Location: ")
                .Append(Escape(Value(warehouseLocation)))
                .Append("<span class=\"pipe\">|</span>Receipt Date Range: ")
                .Append(Escape(Value(receiptDateRange)))
                .Append("</p><div class=\"rule\"></div><div class=\"cards\">");

            foreach (var card in shown)
            {
                AppendCard(html, card, skidsOrPackages);
            }

            for (var filler = shown.Count; filler < CardsPerPage; filler++)
            {
                html.Append("<article class=\"card pad\"></article>");
            }

            html.Append("</div><footer><span>").Append(PageFooterText).Append("</span><span>Page ")
                .Append(page + 1).Append(" of ").Append(pageCount).Append("</span></footer>");
            html.Append("</section>");
            sections.Add(html.ToString());
        }

        return sections;
    }

    private static string DocumentHead =>
        "<!doctype html><html><head><meta charset=\"utf-8\"><title>"
        + SheetTitle
        + "</title><style>"
        + SheetCss
        + "</style></head><body>";

    private const string DocumentFoot = "</body></html>";

    /// <summary>
    private static void AppendCard(
        StringBuilder html,
        Model_Tool_MaterialAvailabilityCard card,
        IReadOnlyDictionary<string, int>? skids
    )
    {
        html.Append("<article class=\"card\"><header class=\"strip\">");
        html.Append("<div class=\"part\"><span class=\"label\">Part Number</span><span class=\"value mono\">")
            .Append(Escape(Value(card.PartId, "—")))
            .Append("</span></div>");
        html.Append("<div class=\"description\"><span class=\"label\">Description</span><span class=\"value\">")
            .Append(Escape(Description(card)))
            .Append("</span></div>");
        html.Append("<div class=\"number\"><span class=\"label\">Quantity</span><span class=\"value\">")
            .Append(Escape(Number(card.TotalPositiveQuantity)))
            .Append("</span></div>");
        html.Append("<div class=\"number\"><span class=\"label\">Skids / Pkgs</span><span class=\"value\">")
            .Append(Escape(Skids(skids, card.PartId)))
            .Append("</span></div></header>");

        html.Append("<div class=\"grid\"><div class=\"head\">Location</div><div class=\"head qty\">Qty</div>");

        for (var line = 0; line < WriteInRows; line++)
        {
            var shade = line % 2 == 1 ? " alt" : string.Empty;

            html.Append("<div class=\"loc").Append(shade).Append("\"></div>");
            html.Append("<div class=\"qty").Append(shade).Append("\"></div>");
        }

        html.Append("<div class=\"total\">Total</div><div class=\"totalbox\"></div></div>");
        html.Append("</article>");
    }

    private const string SheetCss =
        "@page{size:8.5in 11in;margin:0}"
        + "html,body{margin:0;padding:0;background:#fff;font-family:'Segoe UI',sans-serif;"
        + "color:#102027;-webkit-print-color-adjust:exact;print-color-adjust:exact}"
        + ".page{width:8.5in;height:11in;box-sizing:border-box;padding:0.30in;display:flex;"
        + "flex-direction:column;overflow:hidden;background:#fff;"
        + "page-break-after:always;break-after:page}"
        + ".page:last-child{page-break-after:auto;break-after:auto}"
        + "h1{margin:0;flex:0 0 auto;text-align:center;font-size:15.5pt;font-weight:700;"
        + "letter-spacing:-0.01em}"
        + ".scope{margin:2pt 0 0;flex:0 0 auto;text-align:center;font-size:8.6pt;color:#3C4F5C}"
        + ".pipe{margin:0 8pt;color:#9AAAB8}"
        + ".rule{margin:8pt 0 9pt;flex:0 0 auto;border-bottom:2pt solid #0B6157}"
        + ".cards{flex:1 1 auto;min-height:0;display:grid;grid-template-columns:repeat(2,minmax(0,1fr));"
        + "grid-template-rows:repeat(4,minmax(0,1fr));gap:6pt}"
        + ".card{min-height:0;display:flex;flex-direction:column;overflow:hidden;"
        + "border:1.25pt solid #263642;border-left:2.5pt solid #0B6157;border-radius:5pt;background:#fff}"
        + ".card.pad{border-color:transparent;background:transparent}"
        + ".strip{flex:0 0 auto;display:grid;grid-template-columns:1.10in minmax(0,1fr) 0.55in 0.55in;"
        + "gap:4pt;align-items:end;padding:2.5pt 5pt 3pt;background:#F2F6F6;"
        + "border-bottom:1.25pt solid #263642}"
        + ".strip div{display:flex;flex-direction:column;gap:1pt;min-width:0}"
        + ".strip .number{text-align:right}"
        + ".label{font-size:6pt;font-weight:700;text-transform:uppercase;letter-spacing:0.05em;color:#4F6470}"
        + ".value{font-size:8pt;font-weight:600;color:#1C2A35;white-space:nowrap;overflow:hidden;"
        + "text-overflow:ellipsis}"
        + ".value.mono{font-family:Consolas,'Cascadia Mono',monospace;font-size:9.2pt;font-weight:700;color:#0B4F47}"
        + ".strip .number .value{font-size:8.8pt;font-weight:700;font-variant-numeric:tabular-nums;color:#102027}"
        + ".grid{flex:1 1 auto;min-height:0;display:grid;grid-template-columns:1fr 30%;"
        + "grid-template-rows:11pt repeat(6,1fr) 15pt}"
        + ".grid>div{display:flex;align-items:center;padding:0 5pt;border-bottom:1pt solid #7C8F9C;"
        + "font-size:8pt;font-variant-numeric:tabular-nums}"
        + ".grid>div.head{font-size:6.8pt;font-weight:700;text-transform:uppercase;letter-spacing:0.05em;"
        + "color:#3C4F5C;background:#F9FBFB;border-bottom:1.25pt solid #4F6470}"
        + ".grid>div.qty{justify-content:flex-end;border-left:1pt solid #7C8F9C}"
        + ".grid>div.alt{background:#FCFDFE}"
        + ".grid>div.total{border-bottom:none;border-top:1.4pt solid #40525F;background:#F6F9F9;"
        + "justify-content:flex-end;font-size:7pt;font-weight:700;text-transform:uppercase;"
        + "letter-spacing:0.05em;color:#354754}"
        + ".grid>div.totalbox{border-bottom:none;border-top:1.4pt solid #40525F;background:#fff;"
        + "border-left:1pt solid #7C8F9C}"
        + "footer{flex:0 0 auto;margin-top:8pt;display:flex;justify-content:space-between;"
        + "font-size:8pt;color:#526473;border-top:1pt solid #D5DFE7;padding-top:4pt}";

    private static string Escape(string value) => WebUtility.HtmlEncode(value);

    private static string Value(string? value, string fallback = "all") =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}



