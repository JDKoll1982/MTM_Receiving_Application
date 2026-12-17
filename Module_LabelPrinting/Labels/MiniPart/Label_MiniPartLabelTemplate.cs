using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.MiniPart;

/// <summary>
/// The cut-apart miniature part label sheet: one 6 x 4 inch mini label carrying four 3 x 2 inch cut
/// labels in a two-by-two grid, each with the MTM logo and the part id, and dashed cut guides along the
/// vertical and horizontal dividers.
/// </summary>
/// <remarks>
/// A line's quantity is the number of cut labels it makes, not the number of sheets. Cut labels are
/// packed four to a sheet in line order, so fifty labels print as twelve four-up sheets and one sheet
/// carrying the remaining two; the unused cells of a partial sheet stay blank.
/// </remarks>
public static class Label_MiniPartLabelTemplate
{
    /// <summary>The label this template prints, as it reads in the print setup.</summary>
    public const string LabelName = "Mini Part Labels";

    /// <summary>This label's stable key.</summary>
    public const string LabelKey = "MiniPartLabel";

    /// <summary>The 6 x 4 inch miniature label sheet, landscape.</summary>
    public const double PageWidthMillimeters = 152.4;

    /// <summary>The height of the 6 x 4 inch miniature label sheet.</summary>
    public const double PageHeightMillimeters = 101.6;

    /// <summary>How many cut labels sit across the sheet.</summary>
    public const int Columns = 2;

    /// <summary>How many cut labels sit down the sheet.</summary>
    public const int Rows = 2;

    /// <summary>How many cut labels one sheet holds.</summary>
    public const int LabelsPerSheet = Columns * Rows;

    /// <summary>Width of one cut label: half the sheet.</summary>
    public const double CellWidthMillimeters = PageWidthMillimeters / Columns;

    /// <summary>Height of one cut label: half the sheet.</summary>
    public const double CellHeightMillimeters = PageHeightMillimeters / Rows;

    /// <summary>Room kept inside each cut label on the left and right.</summary>
    private const double SideMarginMillimeters = 6.35;

    private const double LogoWidthMillimeters = 38.0;

    /// <summary>The logo's own height for its width, preserving the asset's proportions.</summary>
    private const double LogoHeightMillimeters = 19.94;

    private const double LogoTopMillimeters = 5.5;

    private const double PartIdTopMillimeters = 28.5;

    private const double PartIdBottomMillimeters = 45.0;

    private const double PartIdCapHeightMillimeters = 7.5;

    /// <summary>The thickness of a dashed cut guide.</summary>
    private const double CutLineThicknessMillimeters = 0.25;

    /// <summary>The card sheet, landscape.</summary>
    public static Model_LabelPage Page { get; } =
        new(PageWidthMillimeters, PageHeightMillimeters);

    /// <summary>The company logo each cut label carries.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    /// <summary>
    /// Builds one sheet holding between one and four cut labels, filling the cells left to right and
    /// top to bottom.
    /// </summary>
    /// <param name="partIds">The part id for each filled cell, in reading order.</param>
    /// <param name="logoPath">The company logo to draw; the deployed asset when omitted.</param>
    /// <returns>The sheet, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The part list is missing.</exception>
    /// <exception cref="ArgumentException">The sheet carries no part id.</exception>
    /// <exception cref="ArgumentOutOfRangeException">More part ids were supplied than the sheet holds.</exception>
    public static Model_LabelLayout Create(
        IReadOnlyList<string> partIds,
        string? logoPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(partIds);

        if (partIds.Count == 0)
        {
            throw new ArgumentException("A sheet needs at least one part id.", nameof(partIds));
        }

        if (partIds.Count > LabelsPerSheet)
        {
            throw new ArgumentOutOfRangeException(
                nameof(partIds),
                partIds.Count,
                $"A sheet holds at most {LabelsPerSheet} cut labels."
            );
        }

        var logo = logoPath ?? LogoPath;
        var elements = new List<Model_LabelElement>();

        for (var index = 0; index < partIds.Count; index++)
        {
            var row = index / Columns;
            var column = index % Columns;

            AddCutLabel(elements, partIds[index] ?? string.Empty, row, column, index + 1, logo);
        }

        AddCutGuide(elements);

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    /// <summary>
    /// Builds the sheets a run of lines prints: every line contributes one cut label per unit of its
    /// quantity, and the cut labels fill sheets four at a time in line order.
    /// </summary>
    /// <param name="lines">The lines to print, in the order they should come off the printer.</param>
    /// <param name="logoPath">The company logo to draw; the deployed asset when omitted.</param>
    /// <returns>One sheet per printed page, in order; empty when no line carries a label.</returns>
    /// <exception cref="ArgumentNullException">The line list is missing.</exception>
    public static IReadOnlyList<Model_LabelLayout> CreateSheets(
        IReadOnlyList<Model_MiniPartLabelContent> lines,
        string? logoPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(lines);

        var partIds = new List<string>();

        foreach (var line in lines)
        {
            if (line is null)
            {
                continue;
            }

            var partId = line.PartId?.Trim() ?? string.Empty;

            if (partId.Length == 0)
            {
                continue;
            }

            var copies = Model_MiniPartLabelContent.CountCutLabels(line.Quantity);

            for (var copy = 0; copy < copies; copy++)
            {
                partIds.Add(partId);
            }
        }

        if (partIds.Count == 0)
        {
            return (Model_LabelLayout[])[];
        }

        var sheets = new List<Model_LabelLayout>();

        for (var start = 0; start < partIds.Count; start += LabelsPerSheet)
        {
            var count = Math.Min(LabelsPerSheet, partIds.Count - start);
            sheets.Add(Create(partIds.GetRange(start, count), logoPath));
        }

        return sheets;
    }

    private static void AddCutLabel(
        List<Model_LabelElement> elements,
        string partId,
        int row,
        int column,
        int position,
        string logoPath
    )
    {
        var cellLeft = column * CellWidthMillimeters;
        var cellTop = row * CellHeightMillimeters;

        var logoLeft = cellLeft + ((CellWidthMillimeters - LogoWidthMillimeters) / 2d);

        elements.Add(
            new Model_LabelImageElement
            {
                Name = position == 1 ? "Logo" : $"Logo {position}",
                LeftMillimeters = logoLeft,
                TopMillimeters = cellTop + LogoTopMillimeters,
                RightMillimeters = logoLeft + LogoWidthMillimeters,
                BottomMillimeters = cellTop + LogoTopMillimeters + LogoHeightMillimeters,
                ImagePath = logoPath,
            }
        );

        // The first cut label keeps the name the pre-print rule looks for; the other three are numbered
        // so a print can still be traced to the cell it came from.
        elements.Add(
            new Model_LabelTextElement
            {
                Name = position == 1 ? "HeaderText" : $"HeaderText {position}",
                LeftMillimeters = cellLeft + SideMarginMillimeters,
                TopMillimeters = cellTop + PartIdTopMillimeters,
                RightMillimeters = cellLeft + CellWidthMillimeters - SideMarginMillimeters,
                BottomMillimeters = cellTop + PartIdBottomMillimeters,
                Text = partId,
                Style = new Model_LabelTextStyle
                {
                    CapHeightMillimeters = PartIdCapHeightMillimeters,
                    Alignment = Enum_LabelAlignment.Center,
                    Bold = true,
                    Colour = Color.Black,
                },
            }
        );
    }

    private static void AddCutGuide(List<Model_LabelElement> elements)
    {
        var half = CutLineThicknessMillimeters / 2d;
        var dividerX = CellWidthMillimeters;
        var dividerY = CellHeightMillimeters;

        elements.Add(
            new Model_LabelLineElement
            {
                Name = "CutVertical",
                LeftMillimeters = dividerX - half,
                TopMillimeters = 0,
                RightMillimeters = dividerX + half,
                BottomMillimeters = PageHeightMillimeters,
                IsDashed = true,
            }
        );

        elements.Add(
            new Model_LabelLineElement
            {
                Name = "CutHorizontal",
                LeftMillimeters = 0,
                TopMillimeters = dividerY - half,
                RightMillimeters = PageWidthMillimeters,
                BottomMillimeters = dividerY + half,
                IsDashed = true,
            }
        );
    }
}
