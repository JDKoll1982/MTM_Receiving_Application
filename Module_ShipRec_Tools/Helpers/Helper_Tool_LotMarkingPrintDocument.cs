using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;

/// <summary>
/// The Heat / Lot markings report as a table document: what the list was narrowed by, then one row per
/// lot, using the columns the grid is showing.
/// </summary>
/// <remarks>
/// The rows are read through <see cref="Model_Tool_LotMarking"/>'s display properties, which is also
/// what the grid binds to, so the sheet and the screen cannot disagree about a value or a format. The
/// header lines record the filter the sheet was printed under, because a sheet printed from a narrowed
/// list must not later be mistaken for a full one.
/// </remarks>
public static class Helper_Tool_LotMarkingPrintDocument
{
    /// <summary>The document title, which is also the printed heading.</summary>
    public const string DocumentTitle = "Heat / Lot Markings";

    // Nominal widths in millimetres, in the order the columns are offered. They add up to about a
    // letter page's printable width, and a narrower page scales them down rather than clipping them.
    private static readonly Dictionary<string, float> s_widthsMm = new(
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

    /// <summary>Builds the document one print of the markings list makes.</summary>
    /// <param name="rows">The lots the list is showing.</param>
    /// <param name="visibleColumnKeys">The columns the grid is showing, by key.</param>
    /// <param name="headerLines">The filter and sort lines for the top of the sheet.</param>
    /// <returns>The document, ready for the preview.</returns>
    public static Model_PrintDocument Create(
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
            .Select(column => new Model_PrintColumn(
                column.Key,
                column.DisplayName,
                s_widthsMm.TryGetValue(column.Key, out var width) ? width : 0f,
                column.Key == Model_Tool_LotMarkingColumnCatalog.Skids
            ))
            .ToList();

        var blocks = new List<Model_PrintBlock>
        {
            new(
                Enum_PrintBlockKind.Text,
                Text: DocumentTitle,
                Style: Enum_PrintTextStyle.Title
            ),
        };

        blocks.AddRange(
            headerLines
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => new Model_PrintBlock(Enum_PrintBlockKind.Text, Text: line))
        );

        if (rows.Count == 0)
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: "No lots to print."
                )
            );
        }
        else
        {
            blocks.Add(
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Table,
                    Columns: columns,
                    Rows: rows.Select(row =>
                            (IReadOnlyList<string>)columns.Select(column => Value(row, column.Key))
                                .ToList()
                        )
                        .ToList()
                )
            );
        }

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            DocumentTitle,
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks: blocks
        );
    }

    /// <summary>One cell's text, chosen by column key so header and body can never drift apart.</summary>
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
}
