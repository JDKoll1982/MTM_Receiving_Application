using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;

/// <summary>
/// Builds the Heat / Lot markings report as one browser-printable HTML document, using the columns the
/// lot list is showing so the printed sheet and the screen cannot disagree.
/// </summary>
public static class Helper_Tool_LotMarkingReportHtml
{
    /// <summary>The document title, which is also the printed heading.</summary>
    public const string DocumentTitle = Helper_Tool_LotMarkingPrintDocument.DocumentTitle;

    private static readonly Lazy<string?> s_logoDataUri = new(() =>
        Helper_ImageDataUri.TryGetDataUri(
            Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png")
        )
    );

    private static readonly Dictionary<string, float> s_columnWidthsMm = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        [Model_Tool_LotMarkingColumnCatalog.Shape] = 14f,
        [Model_Tool_LotMarkingColumnCatalog.Color] = 18f,
        [Model_Tool_LotMarkingColumnCatalog.Heat] = 40f,
        [Model_Tool_LotMarkingColumnCatalog.Supplier] = 34f,
        [Model_Tool_LotMarkingColumnCatalog.Parts] = 44f,
        [Model_Tool_LotMarkingColumnCatalog.Skids] = 14f,
        [Model_Tool_LotMarkingColumnCatalog.LastLine] = 26f,
    };

    // Leaves room for the masthead, title, meta strip and footer so the last row never clips.
    private const int RowsPerPage = 22;

    /// <summary>Builds the report document for one print of the markings list.</summary>
    /// <param name="rows">The lots the list is showing.</param>
    /// <param name="visibleColumnKeys">The columns the grid is showing, by key.</param>
    /// <param name="headerLines">The filter and sort lines for the top of the sheet.</param>
    /// <returns>The whole document, ready for a browser.</returns>
    public static string BuildDocument(
        IReadOnlyList<Model_Tool_LotMarking> rows,
        IEnumerable<string> visibleColumnKeys,
        IEnumerable<string> headerLines
    )
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(visibleColumnKeys);
        ArgumentNullException.ThrowIfNull(headerLines);

        var visible = new HashSet<string>(visibleColumnKeys, StringComparer.OrdinalIgnoreCase);
        var columns = Model_Tool_LotMarkingColumnCatalog
            .All.Where(column => visible.Contains(column.Key))
            .ToList();
        var totalWidth = columns.Sum(column => ColumnWidth(column.Key));
        var metaLines = headerLines
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Trim())
            .ToList();
        var printedAt = DateTime.Now;
        var pageCount = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)RowsPerPage));
        var html = new StringBuilder();

        html.Append(
            "<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>"
        )
            .Append(DocumentTitle)
            .Append("</title><style>")
            .Append(ReportCss)
            .Append("</style></head><body>");

        for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            var pageRows = rows
                .Skip(pageIndex * RowsPerPage)
                .Take(RowsPerPage)
                .ToList();

            html.Append("<section class=\"page\">");
            AppendMasthead(html);
            html.Append("<main class=\"report\"><div class=\"title-row\"><h1>")
                .Append(DocumentTitle)
                .Append("</h1><span class=\"count\">")
                .Append(rows.Count.ToString(CultureInfo.InvariantCulture))
                .Append(rows.Count == 1 ? " lot" : " lots")
                .Append("</span></div>");

            AppendMetaStrip(html, metaLines);
            AppendTable(html, columns, pageRows, totalWidth);
            AppendFooter(html, printedAt);
            html.Append("</main></section>");
        }

        html.Append("</body></html>");
        return html.ToString();
    }

    private static void AppendMasthead(StringBuilder html)
    {
        html.Append("<header class=\"masthead\"><div class=\"brand\">")
            .Append(BuildLogoHtml("logo"))
            .Append("<span class=\"company\">Manitowoc Tool &amp; Manufacturing</span>")
            .Append("</div><div class=\"eyebrow\">Heat / Lot Management</div></header>");
    }

    private static string BuildLogoHtml(string cssClass)
    {
        var dataUri = s_logoDataUri.Value;

        return dataUri is null
            ? "<span class=\"logo-fallback\">MTM</span>"
            : $"<img class=\"{cssClass}\" src=\"{dataUri}\" alt=\"MTM\">";
    }

    private static void AppendMetaStrip(StringBuilder html, IReadOnlyList<string> lines)
    {
        if (lines.Count == 0)
        {
            return;
        }

        html.Append("<div class=\"meta-strip\">");
        foreach (var line in lines)
        {
            html.Append("<span>").Append(Escape(line)).Append("</span>");
        }
        html.Append("</div>");
    }

    private static void AppendFooter(StringBuilder html, DateTime printedAt)
    {
        html.Append("<footer class=\"report-footer\"><span class=\"footer-brand\">")
            .Append(BuildLogoHtml("footer-logo"))
            .Append("</span><span>")
            .Append(Escape($"Printed {printedAt:yyyy-MM-dd HH:mm}"))
            .Append("</span></footer>");
    }

    private static void AppendTable(
        StringBuilder html,
        IReadOnlyList<Model_Tool_LotMarkingColumn> columns,
        IReadOnlyList<Model_Tool_LotMarking> rows,
        float totalWidth
    )
    {
        html.Append("<div class=\"table-wrap\"><table class=\"report-table\"><colgroup>");
        foreach (var column in columns)
        {
            var width = totalWidth <= 0 ? 100d / columns.Count : ColumnWidth(column.Key) / totalWidth * 100d;
            html.Append("<col style=\"width:")
                .Append(width.ToString("0.##", CultureInfo.InvariantCulture))
                .Append("%\">");
        }
        html.Append("</colgroup><thead><tr>");
        foreach (var column in columns)
        {
            var isNumeric = column.Key == Model_Tool_LotMarkingColumnCatalog.Skids;
            html.Append(isNumeric ? "<th class=\"num\">" : "<th>")
                .Append(Escape(column.DisplayName))
                .Append("</th>");
        }
        html.Append("</tr></thead><tbody>");

        if (rows.Count == 0)
        {
            html.Append("<tr><td class=\"empty\" colspan=\"")
                .Append(Math.Max(1, columns.Count))
                .Append("\">No lots to print.</td></tr>");
        }
        else
        {
            foreach (var row in rows)
            {
                html.Append("<tr>");
                foreach (var column in columns)
                {
                    var cssClass = CellClass(column.Key);
                    var value = Escape(Value(row, column.Key));
                    html.Append(cssClass.Length == 0 ? "<td>" : $"<td class=\"{cssClass}\">");
                    if (column.Key == Model_Tool_LotMarkingColumnCatalog.Shape)
                    {
                        html.Append("<span class=\"shape-glyph\">").Append(value).Append("</span>");
                    }
                    else
                    {
                        html.Append(value);
                    }
                    html.Append("</td>");
                }
                html.Append("</tr>");
            }
        }

        html.Append("</tbody></table></div>");
    }

    private static float ColumnWidth(string columnKey) =>
        s_columnWidthsMm.TryGetValue(columnKey, out var width) ? width : 10f;

    private static string CellClass(string columnKey) =>
        columnKey switch
        {
            Model_Tool_LotMarkingColumnCatalog.Shape => "shape",
            Model_Tool_LotMarkingColumnCatalog.Skids => "num",
            _ => string.Empty,
        };

    private static string Value(Model_Tool_LotMarking row, string columnKey) =>
        columnKey switch
        {
            Model_Tool_LotMarkingColumnCatalog.Shape => row.ShapeCode,
            Model_Tool_LotMarkingColumnCatalog.Color => row.ColorCode,
            Model_Tool_LotMarkingColumnCatalog.Heat => row.HeatNumber,
            Model_Tool_LotMarkingColumnCatalog.Supplier => row.SupplierText,
            Model_Tool_LotMarkingColumnCatalog.Parts => row.PartsText,
            Model_Tool_LotMarkingColumnCatalog.Skids => row.LineCountText,
            Model_Tool_LotMarkingColumnCatalog.LastLine => row.LastLineText,
            _ => string.Empty,
        };

    private static string Escape(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private const string ReportCss =
        "@page{size:letter;margin:0}"
        + "*{box-sizing:border-box}"
        + "html,body{margin:0;padding:0;background:#eef2f4}"
        + "body{font-family:'Segoe UI',Arial,sans-serif;color:#162832;font-size:10pt;line-height:1.35;"
        + "-webkit-print-color-adjust:exact;print-color-adjust:exact}"
        + ".page{width:8.5in;height:11in;margin:0 auto 18px;padding:0.42in 0.45in 0.38in;"
        + "display:flex;flex-direction:column;overflow:hidden;background:#fff;"
        + "page-break-after:always;break-after:page}"
        + ".page:last-child{page-break-after:auto;break-after:auto}"
        + ".masthead{flex:0 0 auto;display:flex;align-items:center;justify-content:space-between;gap:16px;"
        + "padding-bottom:12px;border-bottom:3px solid #28586a}"
        + ".brand{display:flex;align-items:center;gap:12px}"
        + ".logo{height:46px;width:auto;display:block;flex:0 0 auto}"
        + ".footer-logo{height:18px;width:auto;display:block}"
        + ".logo-fallback{font-size:15pt;font-weight:800;letter-spacing:-.5px;color:#172b37}"
        + ".company{font-size:9pt;font-weight:700;letter-spacing:.08em;text-transform:uppercase;color:#172b37}"
        + ".eyebrow{font-size:8pt;font-weight:700;letter-spacing:.12em;text-transform:uppercase;color:#4d626e}"
        + ".report{flex:1 1 auto;min-height:0;display:flex;flex-direction:column;padding-top:16px}"
        + ".title-row{flex:0 0 auto;display:flex;align-items:center;justify-content:space-between;gap:16px;margin-bottom:12px}"
        + "h1{margin:0;font-size:22pt;line-height:1.1;letter-spacing:-.02em;color:#172b37}"
        + ".count{flex:0 0 auto;border:1px solid #b9c9cd;border-radius:999px;padding:4px 11px;"
        + "background:#f4f8f8;color:#28586a;font-size:9pt;font-weight:700}"
        + ".meta-strip{flex:0 0 auto;display:flex;flex-wrap:wrap;gap:4px 16px;background:#f1f5f5;"
        + "border-left:4px solid #28586a;padding:9px 12px;margin-bottom:14px;"
        + "font-size:8.5pt;line-height:1.45;color:#344b57}"
        + ".meta-strip span{display:inline-flex}"
        + ".table-wrap{flex:0 1 auto;min-height:0;border:1px solid #b9c9cd;border-radius:3px;"
        + "overflow:hidden;margin-bottom:14px}"
        + ".report-table{width:100%;border-collapse:collapse;font-size:8.6pt;table-layout:fixed}"
        + "thead{display:table-header-group}"
        + ".report-table th{text-align:left;vertical-align:bottom;padding:8px 7px;background:#eaf0f1;"
        + "color:#172b37;font-weight:700;border-bottom:1px solid #a7b6bc;line-height:1.22;overflow-wrap:anywhere}"
        + ".report-table td{padding:7px 7px;border-bottom:1px solid #dbe2e5;line-height:1.3;"
        + "overflow-wrap:anywhere;vertical-align:top}"
        + ".report-table tbody tr:nth-child(even) td{background:#f8fafb}"
        + ".report-table tbody tr:last-child td{border-bottom:0}"
        + ".report-table .num{text-align:right;font-variant-numeric:tabular-nums;white-space:nowrap}"
        + ".report-table .shape{font-family:'Segoe UI Symbol','Segoe UI',sans-serif;"
        + "font-variant-emoji:text;line-height:1.1}"
        + ".report-table .shape-glyph{filter:grayscale(1) brightness(0)}"
        + ".report-table .empty{text-align:center;padding:22px 10px;color:#5b6d78;font-style:italic}"
        + ".report-footer{flex:0 0 auto;display:flex;align-items:center;justify-content:space-between;"
        + "gap:16px;margin-top:auto;padding-top:8px;border-top:1px solid #bac7cc;font-size:8pt;color:#516673}"
        + ".footer-brand{display:inline-flex;align-items:center}"
        + "tr{break-inside:avoid;page-break-inside:avoid}"
        + "@media print{html,body{background:#fff}.page{margin:0;box-shadow:none}}";
}
