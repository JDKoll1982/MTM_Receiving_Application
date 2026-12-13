using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// The batch report as a table document: the batch's header, the transfer, one row per skid, the
/// reconciliation and the signature line (T088).
/// </summary>
/// <remarks>
/// Edit mode and the reprint hand-off both reach this one builder, so the two ways of asking for a batch
/// report produce the same document and therefore the same page.
/// </remarks>
public static class Helper_ReceivingBatchReportPrintDocument
{
    private const string NotRecorded = "\u2014";

    /// <summary>Builds the report's document.</summary>
    /// <param name="batch">The batch the report is about.</param>
    /// <param name="skids">The skids it moved.</param>
    /// <param name="tolerance">How much variance the reconciliation accepts.</param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument Create(
        Model_ReprintBatchHandoff batch,
        IReadOnlyList<Model_ReceivingLoad> skids,
        decimal tolerance
    )
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(skids);

        var title = Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportTitle);
        var blocks = new List<Model_PrintBlock>
        {
            new(Enum_PrintBlockKind.Text, Text: title, Style: Enum_PrintTextStyle.Title),
            new(
                Enum_PrintBlockKind.Text,
                Text: Section(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportHeaderSection),
                Style: Enum_PrintTextStyle.Subtitle
            ),
            PairTable(
                ((string Label, string Value)[])[
                    (Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportColumnBatch), batch.BatchId),
                    (
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportColumnTime),
                        FormatTime(batch.CreatedUtc)
                    ),
                    (
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportColumnOperator),
                        OperatorName(batch)
                    ),
                    (
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportColumnSource),
                        SourceModeText(batch.SourceMode)
                    ),
                ]
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: Section(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportTransferSection),
                Style: Enum_PrintTextStyle.Subtitle
            ),
            PairTable(
                ((string Label, string Value)[])[
                    (
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportRowFromPart),
                        batch.SourcePartId
                    ),
                    (
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportRowToPart),
                        batch.TargetPartId
                    ),
                    (
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportRowPurchaseOrders),
                        PurchaseOrders(skids)
                    ),
                    (
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ExpectedTotal),
                        ExpectedTotalText(batch)
                    ),
                ]
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: Section(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportChangesSection),
                Style: Enum_PrintTextStyle.Subtitle
            ),
            new(
                Enum_PrintBlockKind.Table,
                Columns:
                (Model_PrintColumn[])[
                    new Model_PrintColumn(
                        "location",
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldLocation),
                        38f,
                        false
                    ),
                    new Model_PrintColumn(
                        "heat",
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldHeatLot),
                        34f,
                        false
                    ),
                    new Model_PrintColumn(
                        "qty",
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportColumnQty),
                        24f,
                        true
                    ),
                    new Model_PrintColumn(
                        "from",
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportRowFromPart),
                        0f,
                        false
                    ),
                    new Model_PrintColumn(
                        "to",
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportRowToPart),
                        0f,
                        false
                    ),
                ],
                Rows: skids
                    .Select(skid => (IReadOnlyList<string>)
                        new[]
                        {
                            Value(skid.InitialLocation),
                            Value(skid.HeatLotNumber),
                            FormatQuantity(skid.WeightQuantity),
                            Value(batch.SourcePartId),
                            Value(skid.PartID),
                        })
                    .ToList()
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: Section(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportReconciliationSection),
                Style: Enum_PrintTextStyle.Subtitle
            ),
            PairTable(
                ((string Label, string Value)[])[
                    (
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.SelectedTotal),
                        FormatQuantity(batch.SelectedTotal)
                    ),
                    (
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ExpectedTotal),
                        ExpectedTotalText(batch)
                    ),
                    (Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Variance), FormatVariance(batch.Variance)),
                ]
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: BalanceStatement(batch, tolerance),
                Style: Enum_PrintTextStyle.Body
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportSignatureLine),
                Style: Enum_PrintTextStyle.Body
            ),
        };

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            title,
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    private static Model_PrintBlock PairTable(IReadOnlyList<(string Label, string Value)> rows) =>
        new(
            Enum_PrintBlockKind.Table,
            Columns:
            (Model_PrintColumn[])[
                new Model_PrintColumn("label", "Field", 62f, false),
                new Model_PrintColumn("value", "Value", 0f, false),
            ],
            Rows: rows.Select(row => (IReadOnlyList<string>)new[] { row.Label, row.Value }).ToList()
        );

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
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportNotChecked
            ),
            Enum_ReceivingBatchBalanceState.Balanced => Text(
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.Balanced
            ),
            Enum_ReceivingBatchBalanceState.WithinTolerance =>
                $"{Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.WithinTolerance)} ({variance})",
            Enum_ReceivingBatchBalanceState.Over =>
                $"{Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.DoesNotBalance)} "
                    + $"({Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Over)} {variance})",
            _ =>
                $"{Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.DoesNotBalance)} "
                    + $"({Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Short)} {variance})",
        };
    }

    private static string ExpectedTotalText(Model_ReprintBatchHandoff batch) =>
        batch.ExpectedTotal is { } expected
            ? FormatQuantity(expected)
            : Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportNotChecked);

    private static string PurchaseOrders(IReadOnlyList<Model_ReceivingLoad> skids)
    {
        var numbers = skids
            .Select(skid => skid.PoNumber)
            .Where(number => !string.IsNullOrWhiteSpace(number))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return numbers.Count == 0 ? NotRecorded : string.Join(", ", numbers);
    }

    private static string SourceModeText(Enum_DataSourceType sourceMode) =>
        sourceMode switch
        {
            Enum_DataSourceType.Memory => "Working memory",
            Enum_DataSourceType.CurrentLabels => "Current labels",
            Enum_DataSourceType.History => "History",
            _ => sourceMode.ToString(),
        };

    private static string OperatorName(Model_ReprintBatchHandoff batch) =>
        string.IsNullOrWhiteSpace(batch.CreatedByDisplayName) ? NotRecorded : batch.CreatedByDisplayName.Trim();

    private static string FormatQuantity(decimal value) =>
        value.ToString("0.##", CultureInfo.CurrentCulture);

    private static string FormatVariance(decimal? variance) =>
        variance is null ? NotRecorded : variance.Value.ToString("+0.##;-0.##;0", CultureInfo.CurrentCulture);

    private static string FormatTime(DateTime createdUtc) =>
        createdUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.CurrentCulture);

    private static string Value(string? value) =>
        string.IsNullOrWhiteSpace(value) ? NotRecorded : value.Trim();

    private static string Section(string key) => Text(key);

    private static string Text(string key) =>
        ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value) ? value : string.Empty;
}
