using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Core.Helpers.Master;

/// <summary>
/// Builds the two text payloads a master label stores, in the exact shape LabelView 2022 splits on.
/// The separators are a published contract: a different join breaks the printed label.
/// </summary>
public static class Helper_MasterLabelPayload
{
    /// <summary>
    /// Trims a field and replaces any pipe, carriage return, or line feed inside it with one
    /// space, so a value can never split a record or a field. Commas are left alone.
    /// </summary>
    public static string Clean(string? value)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(trimmed.Length);

        foreach (var character in trimmed)
        {
            builder.Append(character is '|' or '\r' or '\n' ? ' ' : character);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Writes a quantity for LabelView: invariant culture with trailing zeros trimmed, so
    /// <c>48</c> stays <c>48</c> and <c>48.5</c> stays <c>48.5</c>.
    /// </summary>
    public static string FormatQuantity(decimal quantity) =>
        quantity.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>
    /// Writes a quantity for a human to read: grouped thousands and no trailing zeros.
    /// </summary>
    /// <remarks>
    /// Display only. The printed payload keeps <see cref="FormatQuantity"/>, whose ungrouped
    /// invariant form is what LabelView parses.
    /// </remarks>
    public static string FormatQuantityForDisplay(decimal quantity) =>
        quantity.ToString("#,##0.##", CultureInfo.CurrentCulture);

    /// <summary>
    /// One entry per row, in selection order, joined with a pipe. An empty lot leaves an empty
    /// entry so the entry count always equals the row count.
    /// </summary>
    public static string BuildLotNumbers(IEnumerable<Model_MasterLabelSourceRow> rows) =>
        string.Join('|', rows.Select(row => Clean(row.HeatLotNumber)));

    /// <summary>
    /// One record per row, in selection order, joined with a newline and no trailing newline.
    /// Each record is <c>LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation</c>.
    /// </summary>
    public static string BuildRowData(IEnumerable<Model_MasterLabelSourceRow> rows) =>
        string.Join(
            '\n',
            rows.Select(row =>
                $"{Clean(row.LoadNumber)}|{FormatQuantity(row.WeightQuantity)}|{Clean(row.HeatLotNumber)}|{Clean(row.InitialLocation)}"
            )
        );
}
