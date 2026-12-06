using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;

namespace MTM_Receiving_Application.Module_Receiving.Services;

/// <summary>
/// Turns a saved batch into the formatted report document the print surface renders.
/// </summary>
/// <remarks>
/// Every operator-facing label comes from a settings key with a default behind it, and every value
/// that came from storage is HTML-encoded, because a heat or lot can contain a character the browser
/// would otherwise treat as markup. Numbers and dates use the invariant culture so the printed page
/// reads the same on any workstation.
/// </remarks>
public sealed class Service_ReceivingBatchReport : IService_ReceivingBatchReport
{
    private const string NotRecorded = "\u2014";

    public Model_FormattedReportDocument Build(
        Model_ReprintBatchHandoff batch,
        IReadOnlyList<Model_ReceivingLoad> skids,
        decimal tolerance
    )
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(skids);

        return new Model_FormattedReportDocument
        {
            DocumentTitle = Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportTitle),
            PageCss = PageCss,
            HtmlFragment = BuildFragment(batch, skids, tolerance),
            PlainText = BuildPlainText(batch, skids, tolerance),
        };
    }

    private static string BuildFragment(
        Model_ReprintBatchHandoff batch,
        IReadOnlyList<Model_ReceivingLoad> skids,
        decimal tolerance
    )
    {
        var html = new StringBuilder();

        html.Append("<h1>").Append(Escape(Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportTitle))).Append("</h1>");

        html.Append("<h2>").Append(Escape(Section(ReceivingSettingsKeys.BatchEdit.UiText.ReportHeaderSection))).Append("</h2>");
        html.Append("<table>");
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportColumnBatch), batch.BatchId);
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportColumnTime), FormatTime(batch.CreatedUtc));
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportColumnOperator), OperatorName(batch));
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportColumnSource), SourceModeText(batch.SourceMode));
        html.Append("</table>");

        html.Append("<h2>").Append(Escape(Section(ReceivingSettingsKeys.BatchEdit.UiText.ReportTransferSection))).Append("</h2>");
        html.Append("<table>");
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportRowFromPart), batch.SourcePartId);
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportRowToPart), batch.TargetPartId);
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportRowPurchaseOrders), PurchaseOrders(skids));
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.ExpectedTotal), ExpectedTotalText(batch));
        html.Append("</table>");

        html.Append("<h2>").Append(Escape(Section(ReceivingSettingsKeys.BatchEdit.UiText.ReportChangesSection))).Append("</h2>");
        html.Append("<table class=\"changes\">");
        html.Append("<thead><tr>");
        html.Append("<th>").Append(Escape(Text(ReceivingSettingsKeys.BatchEdit.UiText.FieldLocation))).Append("</th>");
        html.Append("<th>").Append(Escape(Text(ReceivingSettingsKeys.BatchEdit.UiText.FieldHeatLot))).Append("</th>");
        html.Append("<th class=\"number\">").Append(Escape(Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportColumnQty))).Append("</th>");
        html.Append("<th>").Append(Escape(Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportRowFromPart))).Append("</th>");
        html.Append("<th>").Append(Escape(Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportRowToPart))).Append("</th>");
        html.Append("</tr></thead><tbody>");
        foreach (var skid in skids)
        {
            html.Append("<tr>");
            html.Append("<td>").Append(Escape(skid.InitialLocation)).Append("</td>");
            html.Append("<td>").Append(Escape(skid.HeatLotNumber)).Append("</td>");
            html.Append("<td class=\"number\">").Append(Escape(FormatQuantity(skid.WeightQuantity))).Append("</td>");
            html.Append("<td>").Append(Escape(batch.SourcePartId)).Append("</td>");
            html.Append("<td>").Append(Escape(skid.PartID)).Append("</td>");
            html.Append("</tr>");
        }

        html.Append("</tbody></table>");

        html.Append("<h2>").Append(Escape(Section(ReceivingSettingsKeys.BatchEdit.UiText.ReportReconciliationSection))).Append("</h2>");
        html.Append("<table>");
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.SelectedTotal), FormatQuantity(batch.SelectedTotal));
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.ExpectedTotal), ExpectedTotalText(batch));
        AppendRow(html, Text(ReceivingSettingsKeys.BatchEdit.UiText.Variance), FormatVariance(batch.Variance));
        html.Append("</table>");
        html.Append("<p class=\"balance\">").Append(Escape(BalanceStatement(batch, tolerance))).Append("</p>");

        html.Append("<p class=\"signature\">")
            .Append(Escape(Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportSignatureLine)))
            .Append("</p>");

        return html.ToString();
    }

    private static string BuildPlainText(
        Model_ReprintBatchHandoff batch,
        IReadOnlyList<Model_ReceivingLoad> skids,
        decimal tolerance
    )
    {
        var text = new StringBuilder();
        text.AppendLine(Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportTitle));
        text.AppendLine();

        text.AppendLine(Section(ReceivingSettingsKeys.BatchEdit.UiText.ReportHeaderSection));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.ReportColumnBatch, batch.BatchId));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.ReportColumnTime, FormatTime(batch.CreatedUtc)));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.ReportColumnOperator, OperatorName(batch)));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.ReportColumnSource, SourceModeText(batch.SourceMode)));
        text.AppendLine();

        text.AppendLine(Section(ReceivingSettingsKeys.BatchEdit.UiText.ReportTransferSection));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.ReportRowFromPart, batch.SourcePartId));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.ReportRowToPart, batch.TargetPartId));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.ReportRowPurchaseOrders, PurchaseOrders(skids)));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.ExpectedTotal, ExpectedTotalText(batch)));
        text.AppendLine();

        text.AppendLine(Section(ReceivingSettingsKeys.BatchEdit.UiText.ReportChangesSection));
        foreach (var skid in skids)
        {
            text.AppendLine(
                $"{skid.InitialLocation} | {skid.HeatLotNumber} | {FormatQuantity(skid.WeightQuantity)} | "
                    + $"{batch.SourcePartId} -> {skid.PartID}"
            );
        }

        text.AppendLine();

        text.AppendLine(Section(ReceivingSettingsKeys.BatchEdit.UiText.ReportReconciliationSection));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.SelectedTotal, FormatQuantity(batch.SelectedTotal)));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.ExpectedTotal, ExpectedTotalText(batch)));
        text.AppendLine(Row(ReceivingSettingsKeys.BatchEdit.UiText.Variance, FormatVariance(batch.Variance)));
        text.AppendLine(BalanceStatement(batch, tolerance));
        text.AppendLine();
        text.AppendLine(Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportSignatureLine));

        return text.ToString();
    }

    /// <summary>
    /// The report states the batch as not checked rather than as balanced when no expected total was
    /// entered, because "nothing was compared" and "the numbers agree" are different facts.
    /// </summary>
    private static string BalanceStatement(Model_ReprintBatchHandoff batch, decimal tolerance)
    {
        var reconciliation = Helper_ReceivingBatchReconciliation.Compute(
            batch.SelectedTotal,
            batch.ExpectedTotal,
            tolerance
        );
        var variance = FormatVariance(reconciliation.Variance);

        return reconciliation.BalanceState switch
        {
            Enum_ReceivingBatchBalanceState.Neutral => Text(
                ReceivingSettingsKeys.BatchEdit.UiText.ReportNotChecked
            ),
            Enum_ReceivingBatchBalanceState.Balanced => Text(
                ReceivingSettingsKeys.BatchEdit.UiText.Balanced
            ),
            Enum_ReceivingBatchBalanceState.WithinTolerance =>
                $"{Text(ReceivingSettingsKeys.BatchEdit.UiText.WithinTolerance)} ({variance})",
            Enum_ReceivingBatchBalanceState.Over =>
                $"{Text(ReceivingSettingsKeys.BatchEdit.UiText.DoesNotBalance)} "
                    + $"({Text(ReceivingSettingsKeys.BatchEdit.UiText.Over)} {variance})",
            _ =>
                $"{Text(ReceivingSettingsKeys.BatchEdit.UiText.DoesNotBalance)} "
                    + $"({Text(ReceivingSettingsKeys.BatchEdit.UiText.Short)} {variance})",
        };
    }

    private static string ExpectedTotalText(Model_ReprintBatchHandoff batch) =>
        batch.ExpectedTotal is { } expected
            ? FormatQuantity(expected)
            : Text(ReceivingSettingsKeys.BatchEdit.UiText.ReportNotChecked);

    private static string PurchaseOrders(IReadOnlyList<Model_ReceivingLoad> skids)
    {
        var purchaseOrders = skids
            .Select(skid => skid.PoNumber?.Trim() ?? string.Empty)
            .Where(po => po.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return purchaseOrders.Count == 0 ? NotRecorded : string.Join(", ", purchaseOrders);
    }

    private static string SourceModeText(Enum_DataSourceType sourceMode) =>
        sourceMode switch
        {
            Enum_DataSourceType.CurrentLabels => Text(
                ReceivingSettingsKeys.BatchEdit.UiText.SourceModeCurrentLabels
            ),
            Enum_DataSourceType.History => Text(
                ReceivingSettingsKeys.BatchEdit.UiText.SourceModeHistory
            ),
            _ => Text(ReceivingSettingsKeys.BatchEdit.UiText.SourceModeMemory),
        };

    /// <summary>The operator's name, or the stored id when the session carried no name.</summary>
    private static string OperatorName(Model_ReprintBatchHandoff batch) =>
        string.IsNullOrWhiteSpace(batch.CreatedByDisplayName)
            ? batch.CreatedByUserId.ToString(CultureInfo.InvariantCulture)
            : batch.CreatedByDisplayName;

    private static string FormatQuantity(decimal value) =>
        value.ToString("N0", CultureInfo.InvariantCulture);

    private static string FormatVariance(decimal? variance) =>
        variance is { } value
            ? value.ToString("+0;-0;0", CultureInfo.InvariantCulture)
            : NotRecorded;

    private static string FormatTime(DateTime createdUtc) =>
        createdUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static void AppendRow(StringBuilder html, string label, string value) =>
        html.Append("<tr><th>")
            .Append(Escape(label))
            .Append("</th><td>")
            .Append(Escape(value))
            .Append("</td></tr>");

    private static string Section(string key) => Text(key) + ":";

    private static string Row(string labelKey, string value) => $"{Text(labelKey)}: {value}";

    private static string Escape(string value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private static string Text(string key) =>
        ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
            ? value
            : string.Empty;

    private const string PageCss = """
        @page { size: Letter portrait; margin: 0.4in; }
        body { font-family: 'Segoe UI', Arial, sans-serif; color: #1b1b1b; font-size: 12px; }
        h1 { font-size: 20px; margin: 0 0 12px 0; }
        h2 { font-size: 14px; margin: 18px 0 6px 0; }
        table { width: 100%; border-collapse: collapse; }
        th, td { text-align: left; padding: 4px 8px; border-bottom: 1px solid #d0d0d0; }
        table.changes th { background: #f2f2f2; }
        .number { text-align: right; }
        p.balance { font-weight: 600; margin: 10px 0 0 0; }
        p.signature { margin-top: 36px; }
        """;
}
