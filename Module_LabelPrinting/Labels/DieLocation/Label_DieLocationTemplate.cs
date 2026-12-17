using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.DieLocation;

/// <summary>
/// The MTM Die Location Label: a 6 x 4 inch landscape tag carrying the MTM logo, the black
/// DIE LOCATION banner, one to four part/die cells, the die location and, when the location asks for
/// one, a direction arrow in its bordered box.
/// </summary>
/// <remarks>
/// The layout is chosen automatically from the number of dies: one die uses the single-die layout with
/// a large right-hand arrow box; two to four dies sharing a location use the multi-die grid with a
/// compact bottom-right arrow box. There are no barcodes. The arrow follows the same rack-height rule
/// as the MTM Rack Label and the Home Location Label (1 = up, 0 = down, anything else = none).
/// </remarks>
public static class Label_DieLocationTemplate
{
    /// <summary>The label this template prints, as it reads in the print setup.</summary>
    public const string LabelName = "MTM Die Location Label";

    /// <summary>This label's stable key.</summary>
    public const string LabelKey = "DieLocation";

    /// <summary>The width of the tag, in millimetres.</summary>
    public const double PageWidthMillimeters = 152.4;

    /// <summary>The height of the tag, in millimetres.</summary>
    public const double PageHeightMillimeters = 101.6;

    /// <summary>The most dies one label can carry.</summary>
    public const int MaximumDiesPerLabel = 4;

    /// <summary>The company logo the label draws at the top left.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    private const double LeftEdgeMillimeters = 6.7;

    private const double RightEdgeMillimeters = 145.7;

    private const double HeaderRuleTopMillimeters = 28.8;

    private const double HeaderRuleThicknessMillimeters = 0.6;

    private const double GridBottomMillimeters = 74.2;

    private const double GridBottomThicknessMillimeters = 0.7;

    private const double GridSplitRowTopMillimeters = 51.7;

    private const double GridSplitRowBottomMillimeters = 52.3;

    private const double GridSplitColumnLeftMillimeters = 75.9;

    private const double GridSplitColumnRightMillimeters = 76.5;

    private const double GridBorderThicknessMillimeters = 0.7;

    private const double CaptionCapHeightMillimeters = 3.4;

    private const double SinglePartCapHeightMillimeters = 12.2;

    private const double SingleDieCapHeightMillimeters = 12.2;

    private const double LocationCapHeightMillimeters = 14.5;

    private const double CellCaptionCapHeightMillimeters = 3.2;

    private const double CellValueCapHeightMillimeters = 4.9;

    private const double CellLeftPaddingMillimeters = 3.1;

    private const double SingleArrowBoxLeftMillimeters = 101.3;

    private const double SingleArrowBoxTopMillimeters = 52.5;

    private const double SingleArrowBoxRightMillimeters = 145.5;

    private const double SingleArrowBoxBottomMillimeters = 96.6;

    private const double SingleArrowBoxThicknessMillimeters = 1.9;

    private const double MultiArrowBoxLeftMillimeters = 126.3;

    private const double MultiArrowBoxTopMillimeters = 77.9;

    private const double MultiArrowBoxRightMillimeters = 145.7;

    private const double MultiArrowBoxBottomMillimeters = 97.1;

    private const double MultiArrowBoxThicknessMillimeters = 1.2;

    /// <summary>The 6 x 4 inch tag, landscape.</summary>
    public static Model_LabelPage Page { get; } =
        new(PageWidthMillimeters, PageHeightMillimeters);

    /// <summary>
    /// Builds the die location label for one location and its one to four dies, choosing the single-die
    /// or multi-die layout automatically.
    /// </summary>
    /// <param name="content">The die location and its part/die entries.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted, which lets a caller render the label
    /// where that asset is not on disk.
    /// </param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    /// <exception cref="ArgumentException">The label carries no dies.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The label carries more than four dies.</exception>
    public static Model_LabelLayout Create(
        Model_DieLocationLabel content,
        string? logoPath = null
    )
    {
        ArgumentNullException.ThrowIfNull(content);

        if (content.Dies.Count == 0)
        {
            throw new ArgumentException(
                "A die location label needs at least one die.",
                nameof(content)
            );
        }

        if (content.Dies.Count > MaximumDiesPerLabel)
        {
            throw new ArgumentOutOfRangeException(
                nameof(content),
                content.Dies.Count,
                $"A die location label holds at most {MaximumDiesPerLabel} dies."
            );
        }

        var logo = logoPath ?? LogoPath;
        var location = Helper_RackLabelLocation.Normalize(content.Location);
        var arrow = Helper_RackLabelLocation.ArrowFor(location);
        var pointsUp = string.Equals(
            arrow,
            Helper_RackLabelLocation.UpArrow,
            StringComparison.Ordinal
        );

        var elements = new List<Model_LabelElement>();
        AddHeader(elements, logo);

        if (content.Dies.Count == 1)
        {
            AddSingleDieLayout(
                elements,
                content.Dies[0],
                location,
                pointsUp,
                arrow.Length > 0
            );
        }
        else
        {
            AddMultiDieLayout(elements, content.Dies, location, pointsUp, arrow.Length > 0);
        }

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    private static void AddHeader(List<Model_LabelElement> elements, string logo)
    {
        elements.Add(Image("Image1", 5.7, 5.0, 47.7, 27.0, logo));
        elements.Add(Rule("HeaderBannerFill", 58.0, 6.9, RightEdgeMillimeters, 22.6));
        elements.Add(
            Text(
                "HeaderBannerText",
                59.0,
                8.0,
                RightEdgeMillimeters - 1.0,
                21.5,
                6.4,
                Enum_LabelAlignment.Center,
                "DIE LOCATION",
                Color.White,
                bold: true
            )
        );
        elements.Add(
            Rule(
                "HeaderRule",
                LeftEdgeMillimeters,
                HeaderRuleTopMillimeters,
                RightEdgeMillimeters,
                HeaderRuleTopMillimeters + HeaderRuleThicknessMillimeters
            )
        );
    }

    private static void AddSingleDieLayout(
        List<Model_LabelElement> elements,
        Model_DieLocationEntry die,
        string location,
        bool pointsUp,
        bool hasArrow
    )
    {
        elements.Add(
            Text(
                "PartNumberCaption",
                LeftEdgeMillimeters,
                30.9,
                90.0,
                36.5,
                CaptionCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                "PART NUMBER:",
                Color.Black,
                bold: true
            )
        );
        elements.Add(
            Text(
                "HeaderText",
                LeftEdgeMillimeters,
                36.6,
                RightEdgeMillimeters,
                50.8,
                SinglePartCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                die.PartNumber,
                Color.Black,
                bold: true
            )
        );
        elements.Add(
            Text(
                "DieCaption",
                LeftEdgeMillimeters,
                52.5,
                90.0,
                58.0,
                CaptionCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                "DIE / FGT #:",
                Color.Black,
                bold: true
            )
        );
        elements.Add(
            Text(
                "DieNumberText",
                LeftEdgeMillimeters,
                58.5,
                hasArrow ? 96.0 : RightEdgeMillimeters,
                72.0,
                SingleDieCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                die.DieNumber,
                Color.Black,
                bold: true
            )
        );
        elements.Add(
            Rule(
                "LowerRule",
                LeftEdgeMillimeters,
                74.2,
                hasArrow ? 95.1 : RightEdgeMillimeters,
                74.9
            )
        );
        elements.Add(
            Text(
                "LocationCaption",
                LeftEdgeMillimeters,
                76.3,
                80.0,
                81.5,
                CaptionCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                "LOCATION:",
                Color.Black,
                bold: true
            )
        );
        elements.Add(
            Text(
                "LocationText",
                LeftEdgeMillimeters,
                81.6,
                hasArrow ? 99.0 : RightEdgeMillimeters,
                98.2,
                LocationCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                location,
                Color.Black,
                bold: true
            )
        );

        if (hasArrow)
        {
            AddArrowBox(
                elements,
                SingleArrowBoxLeftMillimeters,
                SingleArrowBoxTopMillimeters,
                SingleArrowBoxRightMillimeters,
                SingleArrowBoxBottomMillimeters,
                SingleArrowBoxThicknessMillimeters
            );
            elements.Add(
                new Model_LabelArrowElement
                {
                    Name = "Arrow",
                    LeftMillimeters = 103.5,
                    TopMillimeters = 54.8,
                    RightMillimeters = 143.3,
                    BottomMillimeters = 94.4,
                    PointsUp = pointsUp,
                }
            );
        }
    }

    private static void AddMultiDieLayout(
        List<Model_LabelElement> elements,
        IReadOnlyList<Model_DieLocationEntry> dies,
        string location,
        bool pointsUp,
        bool hasArrow
    )
    {
        AddGridFrame(elements, dies.Count);
        AddDieCells(elements, dies);

        elements.Add(
            Text(
                "LocationCaption",
                LeftEdgeMillimeters,
                76.3,
                80.0,
                81.5,
                CaptionCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                "LOCATION:",
                Color.Black,
                bold: true
            )
        );
        elements.Add(
            Text(
                "LocationText",
                LeftEdgeMillimeters,
                81.6,
                hasArrow ? 122.0 : RightEdgeMillimeters,
                98.2,
                LocationCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                location,
                Color.Black,
                bold: true
            )
        );

        if (hasArrow)
        {
            AddArrowBox(
                elements,
                MultiArrowBoxLeftMillimeters,
                MultiArrowBoxTopMillimeters,
                MultiArrowBoxRightMillimeters,
                MultiArrowBoxBottomMillimeters,
                MultiArrowBoxThicknessMillimeters
            );
            elements.Add(
                new Model_LabelArrowElement
                {
                    Name = "Arrow",
                    LeftMillimeters = 127.6,
                    TopMillimeters = 79.2,
                    RightMillimeters = 144.4,
                    BottomMillimeters = 95.8,
                    PointsUp = pointsUp,
                }
            );
        }
    }

    private static void AddGridFrame(List<Model_LabelElement> elements, int dieCount)
    {
        elements.Add(
            Rule(
                "GridLeft",
                LeftEdgeMillimeters,
                HeaderRuleTopMillimeters,
                LeftEdgeMillimeters + GridBorderThicknessMillimeters,
                GridBottomMillimeters + GridBottomThicknessMillimeters
            )
        );
        elements.Add(
            Rule(
                "GridRight",
                RightEdgeMillimeters - GridBorderThicknessMillimeters,
                HeaderRuleTopMillimeters,
                RightEdgeMillimeters,
                GridBottomMillimeters + GridBottomThicknessMillimeters
            )
        );
        elements.Add(
            Rule(
                "GridBottom",
                LeftEdgeMillimeters,
                GridBottomMillimeters,
                RightEdgeMillimeters,
                GridBottomMillimeters + GridBottomThicknessMillimeters
            )
        );

        if (dieCount == 4)
        {
            elements.Add(
                Rule(
                    "GridColumnDivider",
                    GridSplitColumnLeftMillimeters,
                    HeaderRuleTopMillimeters,
                    GridSplitColumnRightMillimeters,
                    GridBottomMillimeters + GridBottomThicknessMillimeters
                )
            );
        }
        else if (dieCount == 3)
        {
            elements.Add(
                Rule(
                    "GridColumnDivider",
                    GridSplitColumnLeftMillimeters,
                    HeaderRuleTopMillimeters,
                    GridSplitColumnRightMillimeters,
                    GridSplitRowBottomMillimeters
                )
            );
        }

        if (dieCount >= 2)
        {
            elements.Add(
                Rule(
                    "GridRowDivider",
                    LeftEdgeMillimeters,
                    GridSplitRowTopMillimeters,
                    RightEdgeMillimeters,
                    GridSplitRowBottomMillimeters
                )
            );
        }
    }

    private static void AddDieCells(
        List<Model_LabelElement> elements,
        IReadOnlyList<Model_DieLocationEntry> dies
    )
    {
        var cells = GetCellBounds(dies.Count);

        for (var index = 0; index < dies.Count; index++)
        {
            var cell = cells[index];
            var die = dies[index];
            var number = index + 1;
            var left = cell.Left + CellLeftPaddingMillimeters;
            var right = cell.Right - CellLeftPaddingMillimeters;
            var top = cell.Top + 1.4;

            elements.Add(
                Text(
                    $"Die{number}Caption",
                    left,
                    top,
                    right,
                    top + 5.4,
                    CellCaptionCapHeightMillimeters,
                    Enum_LabelAlignment.Left,
                    $"PART / DIE {number}:",
                    Color.Black,
                    bold: true
                )
            );
            elements.Add(
                Text(
                    number == 1 ? "HeaderText" : $"HeaderText{number}",
                    left,
                    top + 5.0,
                    right,
                    top + 12.0,
                    CellValueCapHeightMillimeters,
                    Enum_LabelAlignment.Left,
                    die.PartNumber,
                    Color.Black,
                    bold: true
                )
            );
            elements.Add(
                Text(
                    $"Die{number}NumberText",
                    left,
                    top + 11.8,
                    right,
                    top + 19.4,
                    CellValueCapHeightMillimeters,
                    Enum_LabelAlignment.Left,
                    die.DieNumber,
                    Color.Black,
                    bold: true
                )
            );
        }
    }

    /// <summary>
    /// The cell rectangles for the chosen die count. Two dies stack in one full-width column; three
    /// dies put the first two across the top row with the third spanning both columns along the bottom
    /// row; four dies use a 2 x 2 grid in the mocked reading order (1 top-left, 2 top-right, 3
    /// bottom-left, 4 bottom-right).
    /// </summary>
    private static IReadOnlyList<(double Left, double Right, double Top, double Bottom)> GetCellBounds(
        int dieCount
    )
    {
        const double top = HeaderRuleTopMillimeters + HeaderRuleThicknessMillimeters;
        const double topRowBottom = GridSplitRowTopMillimeters;
        const double bottomRowTop = GridSplitRowBottomMillimeters;
        const double bottomRowBottom = GridBottomMillimeters;
        const double leftColumnRight = GridSplitColumnLeftMillimeters;
        const double rightColumnLeft = GridSplitColumnRightMillimeters;

        var cells = dieCount switch
        {
            2 => new (double Left, double Right, double Top, double Bottom)[]
            {
                (LeftEdgeMillimeters, RightEdgeMillimeters, top, topRowBottom),
                (LeftEdgeMillimeters, RightEdgeMillimeters, bottomRowTop, bottomRowBottom),
            },
            3 => new (double Left, double Right, double Top, double Bottom)[]
            {
                (LeftEdgeMillimeters, leftColumnRight, top, topRowBottom),
                (rightColumnLeft, RightEdgeMillimeters, top, topRowBottom),
                (LeftEdgeMillimeters, RightEdgeMillimeters, bottomRowTop, bottomRowBottom),
            },
            _ => new (double Left, double Right, double Top, double Bottom)[]
            {
                (LeftEdgeMillimeters, leftColumnRight, top, topRowBottom),
                (rightColumnLeft, RightEdgeMillimeters, top, topRowBottom),
                (LeftEdgeMillimeters, leftColumnRight, bottomRowTop, bottomRowBottom),
                (rightColumnLeft, RightEdgeMillimeters, bottomRowTop, bottomRowBottom),
            },
        };

        return cells;
    }

    private static void AddArrowBox(
        List<Model_LabelElement> elements,
        double left,
        double top,
        double right,
        double bottom,
        double thickness
    )
    {
        elements.Add(Rule("ArrowBoxTop", left, top, right, top + thickness));
        elements.Add(Rule("ArrowBoxBottom", left, bottom - thickness, right, bottom));
        elements.Add(Rule("ArrowBoxLeft", left, top, left + thickness, bottom));
        elements.Add(Rule("ArrowBoxRight", right - thickness, top, right, bottom));
    }

    private static Model_LabelTextElement Text(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        double capHeightMillimeters,
        Enum_LabelAlignment alignment,
        string text,
        Color colour,
        bool bold
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
            Text = text,
            Style = new Model_LabelTextStyle
            {
                FontFamily = "Arial",
                CapHeightMillimeters = capHeightMillimeters,
                Alignment = alignment,
                Bold = bold,
                Colour = colour,
            },
        };

    private static Model_LabelLineElement Rule(
        string name,
        double left,
        double top,
        double right,
        double bottom
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
        };

    private static Model_LabelImageElement Image(
        string name,
        double left,
        double top,
        double right,
        double bottom,
        string imagePath
    ) =>
        new()
        {
            Name = name,
            LeftMillimeters = left,
            TopMillimeters = top,
            RightMillimeters = right,
            BottomMillimeters = bottom,
            ImagePath = imagePath,
        };
}
