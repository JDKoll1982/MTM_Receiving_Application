using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Core.Helpers.Master;

/// <summary>
/// Groups a master label's source rows into the printed part / quantity / PO lines and converts those
/// lines to and from the pipe/newline text stored in <c>master_label_data.line_data</c>.
/// </summary>
public static class Helper_MasterLabelLines
{
    private const char FieldSeparator = '|';

    private const char LineSeparator = '\n';

    /// <summary>
    /// Groups the rows by part and PO number in first-seen order, summing each group's quantity, so
    /// several loads of the same part on the same PO print as one line.
    /// </summary>
    /// <param name="rows">The master label's selected source rows.</param>
    /// <returns>One line per distinct part and PO pair, in selection order.</returns>
    public static IReadOnlyList<Model_MasterLabelLine> Group(
        IReadOnlyList<Model_MasterLabelSourceRow>? rows
    )
    {
        if (rows is null || rows.Count == 0)
        {
            return Array.Empty<Model_MasterLabelLine>();
        }

        var groups = new List<LineGroup>();

        foreach (var row in rows)
        {
            var partId = row.PartId?.Trim() ?? string.Empty;
            var poNumber = row.PoNumber?.Trim() ?? string.Empty;

            var group = groups.FirstOrDefault(candidate =>
                string.Equals(candidate.PartId, partId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(
                    candidate.PoNumber,
                    poNumber,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            if (group is null)
            {
                groups.Add(
                    new LineGroup(partId, poNumber) { PieceQuantity = row.WeightQuantity }
                );
            }
            else
            {
                group.PieceQuantity += row.WeightQuantity;
            }
        }

        return groups
            .Select(group => new Model_MasterLabelLine
            {
                PartId = group.PartId,
                PoNumber = group.PoNumber,
                PieceQuantity = group.PieceQuantity,
            })
            .ToList();
    }

    /// <summary>
    /// One record per line, newline separated and with no trailing newline; each record is
    /// <c>PartId|Quantity|PoNumber</c>.
    /// </summary>
    /// <param name="lines">The lines the label prints.</param>
    /// <returns>The text stored in <c>master_label_data.line_data</c>.</returns>
    public static string BuildLineData(IEnumerable<Model_MasterLabelLine>? lines)
    {
        if (lines is null)
        {
            return string.Empty;
        }

        return string.Join(
            LineSeparator,
            lines.Select(line =>
                $"{Helper_MasterLabelPayload.Clean(line.PartId)}|{Helper_MasterLabelPayload.FormatQuantity(line.PieceQuantity)}|{Helper_MasterLabelPayload.Clean(line.PoNumber)}"
            )
        );
    }

    /// <summary>
    /// Reads <c>line_data</c> back into lines. When the stored text is empty, as for a row written
    /// before lines were kept, the single part, PO and total on the row become one line so the label
    /// still prints what the row recorded.
    /// </summary>
    /// <param name="lineData">The stored <c>line_data</c> text.</param>
    /// <param name="fallbackPartId">The row's part id, used when <paramref name="lineData"/> is empty.</param>
    /// <param name="fallbackPoNumber">The row's PO number, used when <paramref name="lineData"/> is empty.</param>
    /// <param name="fallbackPieceQuantity">The row's piece quantity, used when <paramref name="lineData"/> is empty.</param>
    /// <returns>The lines the label prints.</returns>
    public static IReadOnlyList<Model_MasterLabelLine> Parse(
        string? lineData,
        string? fallbackPartId = null,
        string? fallbackPoNumber = null,
        decimal fallbackPieceQuantity = 0m
    )
    {
        var lines = new List<Model_MasterLabelLine>();

        if (!string.IsNullOrWhiteSpace(lineData))
        {
            foreach (
                var record in lineData.Split(
                    LineSeparator,
                    StringSplitOptions.RemoveEmptyEntries
                )
            )
            {
                var fields = record.Split(FieldSeparator);
                if (fields.Length < 3)
                {
                    continue;
                }

                _ = decimal.TryParse(
                    fields[1],
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out var quantity
                );

                lines.Add(
                    new Model_MasterLabelLine
                    {
                        PartId = fields[0].Trim(),
                        PieceQuantity = quantity,
                        PoNumber = fields[2].Trim(),
                    }
                );
            }
        }

        if (lines.Count == 0)
        {
            lines.Add(
                new Model_MasterLabelLine
                {
                    PartId = fallbackPartId?.Trim() ?? string.Empty,
                    PoNumber = fallbackPoNumber?.Trim() ?? string.Empty,
                    PieceQuantity = fallbackPieceQuantity,
                }
            );
        }

        return lines;
    }

    /// <summary>
    /// The distinct non-empty values in first-seen order, trimmed and joined with a comma and a space,
    /// for the master label columns that summarize every line the label covers.
    /// </summary>
    /// <param name="values">The raw values, one per source row.</param>
    /// <returns>The comma-separated distinct list.</returns>
    public static string JoinDistinct(IEnumerable<string?> values)
    {
        var distinct = new List<string>();

        foreach (var value in values)
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (trimmed.Length == 0)
            {
                continue;
            }

            if (!distinct.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
            {
                distinct.Add(trimmed);
            }
        }

        return string.Join(", ", distinct);
    }

    private sealed class LineGroup(string partId, string poNumber)
    {
        public string PartId { get; } = partId;

        public string PoNumber { get; } = poNumber;

        public decimal PieceQuantity { get; set; }
    }
}
