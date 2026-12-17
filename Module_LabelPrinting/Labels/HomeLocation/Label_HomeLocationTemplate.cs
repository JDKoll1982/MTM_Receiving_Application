using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Module_LabelPrinting.Labels.HomeLocation;

/// <summary>
/// The MTM Home Location Label: a 6 x 4 inch landscape tag carrying the MTM logo, the HOME LOCATION
/// banner, the part number, its home location and, when the location asks for one, a direction arrow.
/// </summary>
/// <remarks>
/// Built from the operator's mockups rather than decoded from a label file. There are no barcodes on
/// this label. The arrow follows the same rack-height rule as the MTM Rack Label and its box is left
/// off entirely when the location gives no arrow.
/// </remarks>
public static class Label_HomeLocationTemplate
{
    /// <summary>The label this template prints, as it reads in the print setup.</summary>
    public const string LabelName = "MTM Home Location Label";

    /// <summary>This label's stable key.</summary>
    public const string LabelKey = "HomeLocation";

    /// <summary>The width of the tag, in millimetres.</summary>
    public const double PageWidthMillimeters = 152.4;

    /// <summary>The height of the tag, in millimetres.</summary>
    public const double PageHeightMillimeters = 101.6;

    /// <summary>The company logo the label draws at the top left.</summary>
    public static string LogoPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "Assets", "MTMLogoTransparent.png");

    private const double LeftEdgeMillimeters = 9.0;

    private const double RightEdgeMillimeters = 144.7;

    private const double ArrowBoxLeftMillimeters = 102.5;

    private const double ArrowBoxTopMillimeters = 53.0;

    private const double ArrowBoxRightMillimeters = 144.7;

    private const double ArrowBoxBottomMillimeters = 96.4;

    private const double ArrowBoxThicknessMillimeters = 1.7;

    private const double CaptionCapHeightMillimeters = 3.2;

    private const double PartNumberCapHeightMillimeters = 12.5;

    private const double LocationCapHeightMillimeters = 14.0;

    /// <summary>The 6 x 4 inch tag, landscape.</summary>
    public static Model_LabelPage Page { get; } =
        new(PageWidthMillimeters, PageHeightMillimeters);

    /// <summary>
    /// Builds the label for one part number and its home location.
    /// </summary>
    /// <param name="content">The part number and home location to print.</param>
    /// <param name="logoPath">
    /// The company logo to draw; the deployed asset when omitted, which lets a caller render the label
    /// where that asset is not on disk.
    /// </param>
    /// <returns>The label, ready to draw.</returns>
    /// <exception cref="ArgumentNullException">The content is missing.</exception>
    public static Model_LabelLayout Create(Model_HomeLocationContent content, string? logoPath = null)
    {
        ArgumentNullException.ThrowIfNull(content);

        var logo = logoPath ?? LogoPath;
        var partNumber = content.PartNumber?.Trim() ?? string.Empty;
        var location = Helper_RackLabelLocation.Normalize(content.Location);
        var arrow = Helper_RackLabelLocation.ArrowFor(location);
        var hasArrow = arrow.Length > 0;
        var textRight = hasArrow ? ArrowBoxLeftMillimeters - 5.6 : RightEdgeMillimeters;

        var elements = new List<Model_LabelElement>
        {
            Image("Image1", 5.7, 6.0, 45.7, 27.0, logo),
            Rule("HomeLocationBannerFill", 60.6, 8.6, RightEdgeMillimeters, 23.9),
            Text(
                "HomeLocationBannerText",
                61.6,
                9.5,
                RightEdgeMillimeters - 1.0,
                23.0,
                6.7,
                Enum_LabelAlignment.Center,
                "HOME LOCATION",
                Color.White,
                bold: true
            ),
            Rule("Rule1", LeftEdgeMillimeters, 29.0, RightEdgeMillimeters, 29.7),
            Text(
                "PartNumberCaption",
                LeftEdgeMillimeters,
                31.5,
                80.0,
                36.0,
                CaptionCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                "PART NUMBER:",
                Color.Black,
                bold: true
            ),
            Text(
                "HeaderText",
                LeftEdgeMillimeters,
                36.5,
                RightEdgeMillimeters,
                52.0,
                PartNumberCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                partNumber,
                Color.Black,
                bold: true
            ),
            Rule("Rule2", LeftEdgeMillimeters, 60.0, textRight, 60.7),
            Text(
                "LocationCaption",
                LeftEdgeMillimeters,
                64.5,
                80.0,
                69.0,
                CaptionCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                "LOCATION:",
                Color.Black,
                bold: true
            ),
            Text(
                "LocationText",
                LeftEdgeMillimeters,
                70.0,
                textRight,
                91.0,
                LocationCapHeightMillimeters,
                Enum_LabelAlignment.Left,
                location,
                Color.Black,
                bold: true
            ),
        };

        if (hasArrow)
        {
            AddArrowBox(elements);
            elements.Add(
                new Model_LabelArrowElement
                {
                    Name = "Arrow",
                    LeftMillimeters = 104.2,
                    TopMillimeters = 54.7,
                    RightMillimeters = 143.0,
                    BottomMillimeters = 94.7,
                    PointsUp = string.Equals(
                        arrow,
                        Helper_RackLabelLocation.UpArrow,
                        StringComparison.Ordinal
                    ),
                }
            );
        }

        return new Model_LabelLayout(LabelName, Page, elements);
    }

    private static void AddArrowBox(List<Model_LabelElement> elements)
    {
        elements.Add(
            Rule(
                "ArrowBoxTop",
                ArrowBoxLeftMillimeters,
                ArrowBoxTopMillimeters,
                ArrowBoxRightMillimeters,
                ArrowBoxTopMillimeters + ArrowBoxThicknessMillimeters
            )
        );
        elements.Add(
            Rule(
                "ArrowBoxBottom",
                ArrowBoxLeftMillimeters,
                ArrowBoxBottomMillimeters - ArrowBoxThicknessMillimeters,
                ArrowBoxRightMillimeters,
                ArrowBoxBottomMillimeters
            )
        );
        elements.Add(
            Rule(
                "ArrowBoxLeft",
                ArrowBoxLeftMillimeters,
                ArrowBoxTopMillimeters,
                ArrowBoxLeftMillimeters + ArrowBoxThicknessMillimeters,
                ArrowBoxBottomMillimeters
            )
        );
        elements.Add(
            Rule(
                "ArrowBoxRight",
                ArrowBoxRightMillimeters - ArrowBoxThicknessMillimeters,
                ArrowBoxTopMillimeters,
                ArrowBoxRightMillimeters,
                ArrowBoxBottomMillimeters
            )
        );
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
